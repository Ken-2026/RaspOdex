using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;
using Renombra.Core;

namespace Renombra;

public partial class MainWindow
{
    private CancellationTokenSource? _analysis;
    private sealed record SavedBatch(bool Documents, ModeState Rules, FileItem[] Files,
        RenameMove[][] History, string FirstPage, string LastPage);

    private string BatchPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RaspOdex", _documentMode ? "documentos.json" : "fotos.json");

    private void SaveBatch(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var path = BatchPath;
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var batch = new SavedBatch(_documentMode, CaptureMode(), _files.ToArray(),
                _history.Select(group => group.ToArray()).ToArray(), FirstPage.Text, LastPage.Text);
            File.WriteAllText(temp, JsonSerializer.Serialize(batch));
            File.Move(temp, path, true);
            SetStatus($"Lote guardado en este equipo · {_files.Count} archivos · {_history.Count} operaciones.");
        }
        catch (Exception error) { ShowError("No se pudo guardar el lote", error.Message); }
        finally { try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    private void ResumeBatch(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (!File.Exists(BatchPath)) { SetStatus("Aún no hay un lote guardado en este modo."); return; }
        if ((_files.Count > 0 || _history.Count > 0) && MessageBox.Show(this,
            "¿Sustituir la lista y el historial actuales por el lote guardado?", "Reanudar lote",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            var batch = JsonSerializer.Deserialize<SavedBatch>(File.ReadAllText(BatchPath));
            if (batch == null || batch.Documents != _documentMode || batch.Rules == null ||
                batch.Files.Any(file => !Path.IsPathFullyQualified(file.FullPath)) ||
                batch.History.Any(group => group.Any(move => move.Snapshot == null)))
                throw new InvalidDataException("El lote guardado está incompleto.");
            CancelPreview();
            CancelInspector();
            _files.Clear();
            _files.AddRange(batch.Files);
            _history.Clear();
            foreach (var group in batch.History.Reverse()) _history.Push(group);
            RestoreMode(batch.Rules);
            UpdateTools();
            FirstPage.Text = batch.FirstPage;
            LastPage.Text = batch.LastPage;
            ShowCurrentNames();
            RequestPreview("Lote recuperado. Revisa los nombres antes de aplicar cambios.");
        }
        catch (Exception error) { ShowError("No se pudo reanudar el lote", error.Message); }
    }

    private void CancelAnalysis(object sender, RoutedEventArgs e) => _analysis?.Cancel();

    private void RetryErrors(object sender, RoutedEventArgs e)
    {
        if (_documentMode) OnAnalyzeDocuments(sender, e);
        else OnAnalyzePhotos(sender, e);
    }

    private int[] AnalysisIndices(bool retry)
    {
        var errors = _preview.Where(row => row.Status == RenameStatus.Error)
            .Select(row => row.File.FullPath).ToHashSet(PathComparer);
        return Enumerable.Range(0, _files.Count).Where(i =>
        {
            var file = _files[i];
            if (file.Completed || (retry && !errors.Contains(file.FullPath))) return false;
            return _documentMode ? DocumentAnalyzer.Supports(file.FullPath) : PhotoVision.Supports(file.FullPath);
        }).ToArray();
    }

    private async void TreatAsDocument(object sender, RoutedEventArgs e)
    {
        if (_busy || _documentMode || FilesGrid.SelectedItem is not DisplayRow selected) return;
        var index = _files.FindIndex(f => PathComparer.Equals(f.FullPath, selected.Row.File.FullPath));
        if (index < 0 || _files[index].Completed || !PhotoVision.Supports(_files[index].FullPath))
        { SetStatus("Selecciona una fotografía pendiente.", true); return; }
        var file = _files[index];
        var options = DocumentOptions() with { Person = false, Identifier = false, Reference = true };
        CancelPreview();
        SetBusy(true);
        SetStatus("Leyendo el documento fotografiado…");
        try
        {
            var doc = await Task.Run(() => DocumentAnalyzer.AnalyzeAsync(file.FullPath, options));
            var vision = new PhotoVisionResult(doc.SuggestedName, doc.Error) { Snapshot = doc.Snapshot };
            _files[index] = file with { Document = doc, Vision = vision, MoveError = "" };
            if (!TemplateBox.Text.Contains("{imagen}")) TemplateBox.Text = "{imagen}";
        }
        catch (Exception error) { ShowError("No se pudo analizar la foto", error.Message); }
        finally { SetBusy(false); RequestPreview(); }
    }

    private void ExplainRow(object sender, RoutedEventArgs e)
    {
        if (FilesGrid.SelectedItem is not DisplayRow selected) return;
        var row = selected.Row;
        var file = row.File;
        var lines = new List<string> { row.NewName, row.Detail };
        if (file.Document is { } doc)
        {
            lines.Add(doc.Method);
            lines.AddRange(doc.Fields.Select(pair => $"{pair.Key} · {pair.Value}"));
            if (!row.Detail.Contains(doc.Summary)) lines.Add(doc.Summary);
        }
        if (file.Vision is { } photo) lines.Add(photo.Manual ? "Corrección manual · " + photo.Description : "Propuesta visual · " + photo.Description);
        if (file.Metadata is { } metadata) lines.Add($"EXIF · {metadata.DateTaken} {metadata.Camera}");
        if (file.ResolvedLocation is { } location) lines.Add("Ubicación aproximada · " + location.Label);
        lines.Add("Plantilla · " + TemplateBox.Text);
        MessageBox.Show(this, string.Join("\n\n", lines.Where(line => !string.IsNullOrWhiteSpace(line))), "Datos de la propuesta");
    }

    private FileItem[] Unidentified() => _files.Where(f => !f.Completed &&
        (_documentMode ? f.Document?.Error.Length > 0 : f.Vision?.Error.Length > 0)).ToArray();

    private async Task ResolveUnknownAsync()
    {
        var files = Unidentified();
        var answer = MessageBox.Show(this, $"¿Mover {files.Length} archivos a otra carpeta?\nSí · Elegir destino\nNo · Conservarlos en su ubicación y cerrar su tarea",
            "Sin identificar", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel);
        if (answer == MessageBoxResult.Cancel) return;
        var picker = new OpenFolderDialog { Title = "Elegir destino" };
        if (answer == MessageBoxResult.Yes && picker.ShowDialog(this) != true) return;
        CancelPreview();
        SetBusy(true);
        var moves = new List<RenameMove>();
        var failures = new List<string>();
        try
        {
            foreach (var file in files)
            {
                var index = _files.IndexOf(file);
                var name = Path.GetFileName(file.FullPath);
                try
                {
                    if (answer == MessageBoxResult.Yes && !PathComparer.Equals(Path.GetDirectoryName(file.FullPath), picker.FolderName))
                    {
                        var row = new RenameRow(file, name, RenameStatus.Ready, "")
                            { OutputFolder = picker.FolderName, Snapshot = FileStamp.Capture(file.FullPath) };
                        var result = await Task.Run(() => RenameEngine.Apply([row]));
                        moves.AddRange(result);
                        _files[index] = file with { FullPath = result[0].Destination, Completed = true };
                    }
                    else _files[index] = file with { Completed = true };
                }
                catch (Exception error)
                {
                    failures.Add($"{name} · {error.Message}");
                    _files[index] = file with { MoveError = error.Message };
                }
            }
        }
        finally
        {
            if (moves.Count > 0) _history.Push(moves);
            SetBusy(false);
            RequestPreview($"Tareas cerradas · {files.Length - failures.Count}. Fallos · {failures.Count}.");
        }
    }
}
