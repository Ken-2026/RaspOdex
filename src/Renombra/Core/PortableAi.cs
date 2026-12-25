using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;

namespace Renombra.Core;

internal static class PortableAi
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "IA");
    private static readonly string Binary = Path.Combine(Folder, "motor", "llama-server.exe");
    internal static bool Included => Directory.Exists(Folder);
    private static readonly HttpClient Client = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(4) };
    private static readonly SemaphoreSlim Gate = new(1);
    private static bool activeLarge;
    private static readonly string LargeFolder = Path.Combine(Folder, "vision-2b");
    private const string LargeModel = "Qwen3.5-2B-Q4_K_M.gguf";
    internal static bool LargeAvailable => File.Exists(Binary) && File.Exists(Path.Combine(LargeFolder, LargeModel))
        && File.Exists(Path.Combine(LargeFolder, "mmproj-F16.gguf"));
    private static Process? server;
    private static Uri? endpoint;
    private static string session = "";
    static PortableAi() => AppDomain.CurrentDomain.ProcessExit += (_, _) => Stop();

    private static void Stop()
    {
        try { if (server is { HasExited: false }) server.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
        finally { server?.Dispose(); server = null; }
    }

    private static async Task StartAsync(CancellationToken token, bool large)
    {
        if (large && !LargeAvailable) throw new InvalidOperationException("Faltan el modelo visual 2B o su proyector.");
        if (server is { HasExited: false } && activeLarge == large) return;
        Stop();
        activeLarge = large;
        var model = large ? Path.Combine(LargeFolder, LargeModel) : Path.Combine(Folder, "Qwen3.5-0.8B-Q4_K_M.gguf");
        var projector = Path.Combine(large ? LargeFolder : Folder, "mmproj-F16.gguf");
        if (!File.Exists(model) || !File.Exists(projector) || !File.Exists(Binary))
            throw new InvalidOperationException("Falta un componente de la IA integrada. Extrae el paquete completo.");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        endpoint = new Uri($"http://127.0.0.1:{port}/");
        session = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var start = new ProcessStartInfo(Binary) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(Binary)! };
        foreach (var arg in new[] { "-m", model, "--mmproj", projector, "--host", "127.0.0.1", "--port", port.ToString(), "--parallel", "1", "-c", "8192", "--api-key", session, "--alias", session, "--no-webui" })
            start.ArgumentList.Add(arg);
        try
        {
            server = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar la IA integrada.");
            var timer = Stopwatch.StartNew();
            while (!server.HasExited && timer.Elapsed < TimeSpan.FromMinutes(2))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    using var query = Request(HttpMethod.Get, "v1/models");
                    using var response = await Client.SendAsync(query, token);
                    if (response.IsSuccessStatusCode) {
                        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
                        if (json.RootElement.GetProperty("data").EnumerateArray().Any(m => m.GetProperty("id").GetString() == session)) return;
                    }
                }
                catch (HttpRequestException) { }
                await Task.Delay(250, token);
            }
            throw new InvalidOperationException("El motor de IA integrado no pudo cargar el modelo.");
        }
        catch { Stop(); throw; }
    }

    private static HttpRequestMessage Request(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, new Uri(endpoint!, path));
        request.Headers.Authorization = new("Bearer", session);
        return request;
    }

    internal static async Task<string> GenerateAsync(object messages, string schema, CancellationToken token, bool large = false)
    {
        await Gate.WaitAsync(token);
        try
        {
            await StartAsync(token, large);
            using var request = Request(HttpMethod.Post, "v1/chat/completions");
            request.Content = JsonContent.Create(new { model = session, messages, temperature = 0, max_tokens = 384,
                chat_template_kwargs = new { enable_thinking = false },
                response_format = new { type = "json_schema", json_schema = new { name = "resultado", schema = JsonSerializer.Deserialize<JsonElement>(schema) } } });
            using var reply = await Client.SendAsync(request, token);
            reply.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(token));
            return json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "{}";
        }
        finally { Gate.Release(); }
    }
}
