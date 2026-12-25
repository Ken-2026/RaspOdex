using System.Diagnostics;
using System.IO;
using System.Text;
using Windows.Data.Pdf;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Renombra.Core;

internal static class PhotoOcr
{
    internal static async Task<string> ReadAsync(string path, CancellationToken token)
    {
        var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path)).AsTask(token);
        using var stream = await file.OpenReadAsync().AsTask(token);
        return await RecognizeAsync(stream, token);
    }

    private static async Task<string> RecognizeAsync(IRandomAccessStream input, CancellationToken token)
    {
        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
            ?? throw new IOException("Instala el reconocimiento óptico de caracteres de tu idioma en Configuración de Windows.");
        var decoder = await BitmapDecoder.CreateAsync(input).AsTask(token);
        var limit = Math.Min(3200u, OcrEngine.MaxImageDimension);
        var scale = Math.Min(1, (double)limit / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = Math.Max(1u, (uint)(decoder.PixelWidth * scale)),
            ScaledHeight = Math.Max(1u, (uint)(decoder.PixelHeight * scale))
        };
        using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Ignore, transform, ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.DoNotColorManage).AsTask(token);
        var result = await engine.RecognizeAsync(bitmap).AsTask(token);
        return string.Join(Environment.NewLine, result.Lines.Select(line => line.Text));
    }

    internal static async Task<string> RenderAndReadAsync(string path, int number)
    {
        var file = await StorageFile.GetFileFromPathAsync(path);
        var pdf = await PdfDocument.LoadFromFileAsync(file);
        using var page = pdf.GetPage(checked((uint)(number - 1)));
        var size = page.Size;
        var scale = Math.Min(2, 2400 / Math.Max(size.Width, size.Height));
        using var stream = new InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(stream, new PdfPageRenderOptions
        {
            DestinationWidth = Math.Max(1u, (uint)(size.Width * scale)),
            DestinationHeight = Math.Max(1u, (uint)(size.Height * scale))
        });
        stream.Seek(0);
        return await RecognizeAsync(stream, CancellationToken.None);
    }

    // Mantener el renderizado PDF fuera de la ventana principal ante fallos del controlador.
    internal static async Task<string> ReadPdfAsync(string path, int number, CancellationToken token)
    {
        using var worker = new Process
        {
            StartInfo = new ProcessStartInfo(Environment.ProcessPath!)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, Arguments = $"--pdf-ocr {number}"
            }
        };
        if (!worker.Start()) throw new IOException("No se pudo iniciar el lector de PDF.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            var output = worker.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = worker.StandardError.ReadToEndAsync(timeout.Token);
            await worker.StandardInput.WriteLineAsync(Path.GetFullPath(path));
            worker.StandardInput.Close();
            await worker.WaitForExitAsync(timeout.Token);
            if (worker.ExitCode != 0) throw new IOException($"No se pudo leer la página {number}. {await errors}");
            return await output;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new IOException("La lectura de la página tardó demasiado.");
        }
        finally
        {
            try { if (!worker.HasExited) worker.Kill(); } catch (InvalidOperationException) { }
        }
    }
}
