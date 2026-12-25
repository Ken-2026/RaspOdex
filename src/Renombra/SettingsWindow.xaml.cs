using System.IO;
using System.Text.Json;
using System.Windows;
using Renombra.Core;

namespace Renombra;

internal sealed record UserSettings(bool Simple, bool Folders, bool Documents, bool Inspector)
{
    internal static readonly UserSettings Default = new(false, false, true, true);
    internal static string FileName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RaspOdex", "ajustes.v1.json");
}

public partial class SettingsWindow : Window
{
    internal SettingsWindow(UserSettings settings)
    {
        InitializeComponent();
        Simple.IsChecked = settings.Simple;
        Normal.IsChecked = !settings.Simple;
        Folders.IsChecked = settings.Folders;
        Documents.IsChecked = settings.Documents;
        Inspector.IsChecked = settings.Inspector;
#if STORE_BUILD
        SourceHint.Text = "Windows lee la fecha, la cámara y la ubicación GPS si están disponibles. Ocultar el panel no borra los metadatos.";
#else
        SourceHint.Text = ExifMetadataReader.IsAvailable ? "ExifTool lee la fecha, la cámara y la ubicación GPS disponibles." : "ExifTool no está disponible.";
#endif
    }
    internal UserSettings Values => new(Simple.IsChecked == true, Folders.IsChecked == true, Documents.IsChecked == true, Inspector.IsChecked == true);
    private void Save(object sender, RoutedEventArgs e) => DialogResult = true;
    private void Contact(object sender, RoutedEventArgs e) => ((MainWindow)Owner).ShowFeedback(this);
}

public partial class MainWindow
{
    private UserSettings _settings = UserSettings.Default;

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(UserSettings.FileName))
                _settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(UserSettings.FileName)) ?? UserSettings.Default;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            ShowError("No se pudieron leer los ajustes", ex.Message);
        }
        ApplySettings();
    }

    private void StoreSettings(UserSettings next)
    {
        var path = UserSettings.FileName;
        var temp = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(next));
            File.Move(temp, path, true);
            _settings = next;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("No se pudieron guardar los ajustes", ex.Message);
        }
        ApplySettings();
    }

    private void ApplySettings()
    {
        SubfoldersCheck.IsChecked = _settings.Folders;
        if (!_settings.Simple) MoreTools.IsChecked = false;
        UpdateTools();
        InspectorPanel.Visibility = _settings.Inspector && !_documentMode ? FilesGrid.Visibility : Visibility.Collapsed;
        RefreshInspector();
    }

    private void UpdateTools()
    {
        SimpleGuide.Visibility = _settings.Simple ? Visibility.Visible : Visibility.Collapsed;
        bool full = !_settings.Simple || MoreTools.IsChecked == true;
        var advanced = full ? Visibility.Visible : Visibility.Collapsed;
        PhotoLarge.Visibility = PhotoLarge.IsChecked == true ? Visibility.Visible : advanced;
        PhotoGemini.Visibility = PhotoGemini.IsChecked == true ? Visibility.Visible : advanced;
        DocGemini.Visibility = DocGemini.IsChecked == true ? Visibility.Visible : advanced;
        RegexTools.Visibility = FieldTools.Visibility = MetadataTools.Visibility = advanced;
        // Never hide an active rule that may change the result or move files.
        SearchTools.Visibility = full || RegexCheck.IsChecked == true || ExtensionCheck.IsChecked == true ||
            MatchCaseCheck.IsChecked == true || AllMatchesCheck.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        OutputTools.Visibility = full || OutputFolderBox.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_documentMode)
            if (new[] { LocationBox, CityBox, CountryBox, CountryCodeBox, IndicatorBox }.Any(box => box.Text.Length > 0))
                MetadataTools.Visibility = Visibility.Visible;
    }

    private void ToggleTools(object sender, RoutedEventArgs e) => UpdateTools();
    private void RememberFolders(object sender, RoutedEventArgs e) => StoreSettings(_settings with { Folders = SubfoldersCheck.IsChecked == true });
    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true) StoreSettings(dialog.Values);
    }
    internal void ShowFeedback(Window owner) => new FeedbackWindow(_documentMode) { Owner = owner }.ShowDialog();
}
