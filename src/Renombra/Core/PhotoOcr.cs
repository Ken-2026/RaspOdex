using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Media.Imaging;

namespace Renombra.Core;

internal static class PhotoOcr
{
    internal static async Task<string> ReadAsync(string path, CancellationToken token)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is not (".heic" or ".heif"))
            return await RunAsync(path, token, "11");

        var temp = Path.Combine(Path.GetTempPath(), $"RaspOdex-{Guid.NewGuid():N}.png");
        try
        {
            using (var stream = File.OpenRead(path))
            {
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(decoder.Frames[0]);
                using var output = File.Create(temp);
                encoder.Save(output);
            }
            return await RunAsync(temp, token, "11");
        }
        finally { File.Delete(temp); }
    }

    internal static async Task<string> RunAsync(string path, CancellationToken token, string mode)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "tools", "tesseract", "tesseract.exe");
        var system = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Tesseract-OCR", "tesseract.exe");
        var executable = File.Exists(system) ? system : bundled;
        if (!File.Exists(executable)) throw new IOException("Falta Tesseract para leer texto; desmarca OCR o instala el componente.");
        using var process = new Process { StartInfo = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 } };
        process.StartInfo.ArgumentList.Add(path); process.StartInfo.ArgumentList.Add("stdout");
        if (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "tools", "tesseract", "tessdata")))
        { process.StartInfo.ArgumentList.Add("--tessdata-dir"); process.StartInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "tools", "tesseract", "tessdata")); }
        foreach (var arg in new[] { "-l", "spa+eng", "--psm", mode }) process.StartInfo.ArgumentList.Add(arg);
        if (!process.Start()) throw new IOException("No se pudo iniciar el OCR.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException) { try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } token.ThrowIfCancellationRequested(); throw new IOException("El OCR tardó demasiado."); }
        var text = await stdout; var error = await stderr;
        if (process.ExitCode != 0) throw new IOException("El OCR no pudo leer la imagen: " + (error.Length > 300 ? error[..300] : error));
        return text;
    }
}
