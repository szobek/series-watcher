using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SeriesWatcher.Services;

public sealed partial class VlcHttpPlaybackTracker : IPlaybackTracker, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _password;
    private readonly int _port;

    public VlcHttpPlaybackTracker()
    {
        _port = GetFreePort();
        _password = Guid.NewGuid().ToString("N")[..12];

        var handler = new HttpClientHandler
        {
            Credentials = new NetworkCredential(string.Empty, _password),
            PreAuthenticate = true
        };

        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(3)
        };

        var token = Convert.ToBase64String(Encoding.ASCII.GetBytes($":{_password}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", token);
    }

    public bool HasReading { get; private set; }
    public int LastKnownSeconds { get; private set; }
    public int? DurationSeconds { get; private set; }
    public string? CurrentMediaPath { get; private set; }

    public bool LooksFinished =>
        DurationSeconds is > 30 &&
        LastKnownSeconds >= DurationSeconds.Value - 20;

    public string ExtraArguments =>
        $"--extraintf=http --http-port={_port} --http-password={_password} --no-one-instance";

    public async Task SeekToAsync(int seconds, CancellationToken cancellationToken = default)
    {
        if (seconds <= 0)
        {
            return;
        }

        // VLC seek: abszolút másodperc.
        var url =
            $"http://127.0.0.1:{_port}/requests/status.xml?command=seek&val={seconds}";
        await _httpClient.GetStringAsync(url, cancellationToken);
        LastKnownSeconds = seconds;
        HasReading = true;
    }

    public async Task TrackUntilExitAsync(
        Process process,
        int initialSeekSeconds = 0,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        await WaitUntilReadyAsync(process, cancellationToken);

        if (initialSeekSeconds > 0 && !process.HasExited)
        {
            for (var attempt = 0; attempt < 8 && !process.HasExited; attempt++)
            {
                try
                {
                    await SeekToAsync(initialSeekSeconds, cancellationToken);
                    progress?.Report(initialSeekSeconds);
                    break;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    await Task.Delay(400, cancellationToken);
                }
            }
        }

        while (!process.HasExited)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var xml = await _httpClient.GetStringAsync(
                    $"http://127.0.0.1:{_port}/requests/status.xml",
                    cancellationToken);

                if (TryReadStatus(xml, out var time, out var length, out var media))
                {
                    LastKnownSeconds = time;
                    DurationSeconds = length;
                    if (!string.IsNullOrWhiteSpace(media))
                    {
                        CurrentMediaPath = media;
                    }

                    HasReading = true;
                    progress?.Report(time);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // VLC még nem kész, vagy rövid hálózati hiba — folytatjuk.
            }

            try
            {
                await Task.Delay(1500, cancellationToken);
            }
            catch (OperationCanceledException) when (process.HasExited)
            {
                break;
            }
        }

        try
        {
            var xml = await _httpClient.GetStringAsync(
                $"http://127.0.0.1:{_port}/requests/status.xml",
                cancellationToken);
            if (TryReadStatus(xml, out var time, out var length, out var media))
            {
                LastKnownSeconds = time;
                DurationSeconds = length;
                if (!string.IsNullOrWhiteSpace(media))
                {
                    CurrentMediaPath = media;
                }

                HasReading = true;
                progress?.Report(time);
            }
        }
        catch
        {
            // ignore
        }
    }

    public void Dispose() => _httpClient.Dispose();

    public static bool TryReadStatus(string xml, out int timeSeconds, out int? lengthSeconds) =>
        TryReadStatus(xml, out timeSeconds, out lengthSeconds, out _);

    public static bool TryReadStatus(string xml, out int timeSeconds, out int? lengthSeconds, out string? mediaPath)
    {
        timeSeconds = 0;
        lengthSeconds = null;
        mediaPath = null;

        try
        {
            var doc = XDocument.Parse(xml);
            var root = doc.Root;
            if (root is null)
            {
                return false;
            }

            var timeText = root.Element("time")?.Value;
            if (!int.TryParse(timeText, NumberStyles.Integer, CultureInfo.InvariantCulture, out timeSeconds))
            {
                var match = TimeRegex().Match(xml);
                if (!match.Success || !int.TryParse(match.Groups[1].Value, out timeSeconds))
                {
                    return false;
                }
            }

            var lengthText = root.Element("length")?.Value;
            if (int.TryParse(lengthText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var length) && length > 0)
            {
                lengthSeconds = length;
            }

            mediaPath = ExtractMediaPath(root);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? ExtractMediaPath(XElement root)
    {
        var uri = root.Element("currentplid") is not null
            ? root.Descendants("info")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute("name"), "filename", StringComparison.OrdinalIgnoreCase))
                ?.Value
            : null;

        uri ??= root.Descendants("info")
            .FirstOrDefault(e => string.Equals((string?)e.Attribute("name"), "filename", StringComparison.OrdinalIgnoreCase))
            ?.Value;

        if (string.IsNullOrWhiteSpace(uri))
        {
            // Some VLC builds expose the path on meta category only; also try decoded URI-like text in xml via category.
            uri = root.Descendants("info")
                .FirstOrDefault(e => string.Equals((string?)e.Attribute("name"), "title", StringComparison.OrdinalIgnoreCase))
                ?.Value;
        }

        return string.IsNullOrWhiteSpace(uri) ? null : uri.Trim();
    }

    private async Task WaitUntilReadyAsync(Process process, CancellationToken cancellationToken)
    {
        for (var i = 0; i < 20 && !process.HasExited; i++)
        {
            try
            {
                var xml = await _httpClient.GetStringAsync(
                    $"http://127.0.0.1:{_port}/requests/status.xml",
                    cancellationToken);
                if (TryReadStatus(xml, out _, out _))
                {
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // retry
            }

            await Task.Delay(300, cancellationToken);
        }
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    [GeneratedRegex(@"<time>(\d+)</time>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimeRegex();
}
