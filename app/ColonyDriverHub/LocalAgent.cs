using System.Net;
using System.Text;
using System.Text.Json;

namespace ColonyDriverHub;

internal static class LocalAgent
{
    private const int Port = 47831;
    private static readonly HashSet<string> AllowedOrigins = new(StringComparer.OrdinalIgnoreCase)
    {
        "https://colony-driver.pages.dev"
    };

    public static async Task RunAsync()
    {
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
        listener.Prefixes.Add($"http://localhost:{Port}/");
        try
        {
            listener.Start();
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync(); }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                _ = Task.Run(() => HandleAsync(context));
            }
        }
        catch (Exception ex) { WriteLog("Agent could not start: " + ex); }
    }

    private static async Task HandleAsync(HttpListenerContext context)
    {
        try
        {
            var request = context.Request;
            var response = context.Response;
            var origin = request.Headers["Origin"] ?? "";
            if (!AllowedOrigins.Contains(origin))
            {
                response.StatusCode = (int)HttpStatusCode.Forbidden;
                await WriteJsonAsync(response, new { error = "origin_not_allowed" });
                return;
            }

            response.Headers["Access-Control-Allow-Origin"] = origin;
            response.Headers["Vary"] = "Origin";
            response.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
            response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
            response.Headers["Access-Control-Allow-Private-Network"] = "true";
            response.Headers["Cache-Control"] = "no-store";

            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = (int)HttpStatusCode.NoContent;
                return;
            }
            if (request.Url?.AbsolutePath == "/health" && request.HttpMethod == "GET")
            {
                await WriteJsonAsync(response, new { service = "COLONY DRIVER HUB", agent = true, ready = true, version = "0.2.0" });
                return;
            }
            if (request.Url?.AbsolutePath == "/scan" && request.HttpMethod == "POST")
            {
                var report = await Task.Run(DeviceScanner.Scan);
                var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
                response.ContentType = "application/json; charset=utf-8";
                response.StatusCode = (int)HttpStatusCode.OK;
                var bytes = Encoding.UTF8.GetBytes(json);
                response.ContentLength64 = bytes.Length;
                await response.OutputStream.WriteAsync(bytes);
                return;
            }
            response.StatusCode = (int)HttpStatusCode.NotFound;
            await WriteJsonAsync(response, new { error = "not_found" });
        }
        catch (Exception ex)
        {
            WriteLog("Request failed: " + ex);
            try { context.Response.StatusCode = (int)HttpStatusCode.InternalServerError; await WriteJsonAsync(context.Response, new { error = "agent_error" }); } catch { }
        }
        finally { try { context.Response.Close(); } catch { } }
    }

    private static async Task WriteJsonAsync(HttpListenerResponse response, object value)
    {
        response.ContentType = "application/json; charset=utf-8";
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value));
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
    }

    private static void WriteLog(string message)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "COLONY", "DriverHub");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "agent.log"), $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
        }
        catch { }
    }
}
