using System.Net;
using System.Net.Sockets;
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
        var listener = new TcpListener(IPAddress.Loopback, Port);
        try
        {
            listener.Start();
            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = Task.Run(() => HandleAsync(client));
            }
        }
        catch (Exception ex) { WriteLog("Agent could not start or continue: " + ex); }
        finally { listener.Stop(); }
    }

    private static async Task HandleAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var requestText = await ReadHeadersAsync(stream);
                if (string.IsNullOrWhiteSpace(requestText)) return;

                var lines = requestText.Split("\r\n", StringSplitOptions.None);
                var requestLine = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (requestLine.Length < 2) { await RespondAsync(stream, 400, "Bad Request", new { error = "bad_request" }); return; }

                var method = requestLine[0].ToUpperInvariant();
                var path = requestLine[1].Split('?')[0];
                var headers = lines.Skip(1)
                    .Where(line => line.Contains(':'))
                    .Select(line => line.Split(':', 2))
                    .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim(), StringComparer.OrdinalIgnoreCase);

                var host = headers.GetValueOrDefault("Host", "");
                if (host != $"127.0.0.1:{Port}" && host != $"localhost:{Port}")
                { await RespondAsync(stream, 403, "Forbidden", new { error = "invalid_host" }); return; }

                var origin = headers.GetValueOrDefault("Origin", "");
                if (!AllowedOrigins.Contains(origin))
                { await RespondAsync(stream, 403, "Forbidden", new { error = "origin_not_allowed" }); return; }

                if (headers.ContainsKey("Transfer-Encoding"))
                { await RespondAsync(stream, 400, "Bad Request", new { error = "unsupported_transfer_encoding" }, origin); return; }

                if (headers.TryGetValue("Content-Length", out var lengthText))
                {
                    if (!int.TryParse(lengthText, out var bodyLength) || bodyLength < 0 || bodyLength > 8192)
                    { await RespondAsync(stream, 413, "Payload Too Large", new { error = "invalid_body_length" }, origin); return; }
                    var remaining = bodyLength;
                    var buffer = new byte[Math.Min(remaining, 2048)];
                    while (remaining > 0)
                    {
                        var read = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, remaining)));
                        if (read == 0)
                        { await RespondAsync(stream, 400, "Bad Request", new { error = "incomplete_request_body" }, origin); return; }
                        remaining -= read;
                    }
                }

                if (method == "OPTIONS")
                {
                    await RespondAsync(stream, 204, "No Content", null, origin, true);
                    return;
                }
                if (path == "/health" && method == "GET")
                {
                    await RespondAsync(stream, 200, "OK", new { service = "COLONY DRIVER HUB", agent = true, ready = true, version = "0.2.0" }, origin);
                    return;
                }
                if (path == "/specifications" && method == "GET")
                {
                    try
                    {
                        var specifications = await Task.Run(HardwareSpecifications.Read);
                        await RespondAsync(stream, 200, "OK", specifications, origin);
                    }
                    catch (Exception specsError)
                    {
                        WriteLog("Hardware specifications read failed: " + specsError);
                        await RespondAsync(stream, 500, "Internal Server Error",
                            new { error = "specifications_failed", message = specsError.Message, diagnostic = specsError.ToString() }, origin);
                    }
                    return;
                }
                if (path == "/scan" && method == "POST")
                {
                    try
                    {
                        var report = await Task.Run(DeviceScanner.Scan);
                        await RespondAsync(stream, 200, "OK", report, origin);
                    }
                    catch (Exception scanError)
                    {
                        WriteLog("Device scan failed: " + scanError);
                        await RespondAsync(stream, 500, "Internal Server Error",
                            new { error = "scan_failed", message = scanError.Message }, origin);
                    }
                    return;
                }
                await RespondAsync(stream, 404, "Not Found", new { error = "not_found" }, origin);
            }
            catch (Exception ex) { WriteLog("Request failed: " + ex); }
        }
    }

    private static async Task<string> ReadHeadersAsync(NetworkStream stream)
    {
        var builder = new StringBuilder();
        var one = new byte[1];
        while (builder.Length < 16384)
        {
            var count = await stream.ReadAsync(one.AsMemory(0, 1));
            if (count == 0) break;
            builder.Append((char)one[0]);
            if (builder.Length >= 4 && builder.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal)) break;
        }
        return builder.ToString();
    }

    private static async Task RespondAsync(NetworkStream stream, int status, string reason, object? body, string? origin = null, bool preflight = false)
    {
        var json = body is null ? "" : JsonSerializer.Serialize(body, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var payload = Encoding.UTF8.GetBytes(json);
        var headers = new StringBuilder()
            .Append($"HTTP/1.1 {status} {reason}\r\n")
            .Append("Content-Type: application/json; charset=utf-8\r\n")
            .Append($"Content-Length: {payload.Length}\r\n")
            .Append("Connection: close\r\n")
            .Append("Cache-Control: no-store\r\n");
        if (!string.IsNullOrEmpty(origin))
        {
            headers.Append($"Access-Control-Allow-Origin: {origin}\r\n")
                .Append("Vary: Origin\r\n")
                .Append("Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n")
                .Append("Access-Control-Allow-Headers: Content-Type\r\n")
                .Append("Access-Control-Allow-Private-Network: true\r\n");
        }
        if (preflight) headers.Append("Access-Control-Max-Age: 600\r\n");
        headers.Append("\r\n");
        await stream.WriteAsync(Encoding.ASCII.GetBytes(headers.ToString()));
        if (payload.Length > 0) await stream.WriteAsync(payload);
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
