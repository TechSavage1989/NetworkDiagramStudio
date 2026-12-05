using System.Diagnostics;
using System.Net;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NetworkDiagramStudio;

internal sealed record Release(string Tag, string Digest, long Size, string Notes);
internal sealed record FeedCache(string? ETag, string Body, DateTimeOffset Next, bool RateLimited = true);

internal static class Policy
{
    // The feed and asset URLs stay on the original owner; GitHub redirects them after the repository moves.
    internal const string Repo = "TechSavage1989/NetworkDiagramStudio";
    internal const string RepoName = "NetworkDiagramStudio";
    // Owners this repository is published under: before and after its move to the TechSavageWorks organization.
    internal static readonly string[] Owners = { "TechSavage1989", "TechSavageWorks" };
    internal const int MaxFeedRedirects = 2;
    internal const string Asset = "NetworkDiagramStudio.exe";
    internal const long MaxExe = 240L * 1024 * 1024;
    internal static readonly Uri Feed = new($"https://api.github.com/repos/{Repo}/releases?per_page=20");
    internal static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetworkDiagramStudio");
    internal static readonly string Current = typeof(Policy).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .Cast<System.Reflection.AssemblyInformationalVersionAttribute>().Single().InformationalVersion.Split('+')[0];
    static readonly Regex Tag = new(@"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-preview\.(0|[1-9]\d*))?$", RegexOptions.CultureInvariant);
    internal static (Version Core, int Preview)? Parse(string tag)
    {
        var m = Tag.Match(tag);
        if (!m.Success || !Version.TryParse($"{m.Groups[1]}.{m.Groups[2]}.{m.Groups[3]}", out var core)) return null;
        if (!m.Groups[4].Success) return (core, int.MaxValue);
        return int.TryParse(m.Groups[4].Value, out var n) && n < int.MaxValue ? (core, n) : null;
    }
    internal static Uri AssetUri(string tag)
    {
        if (Parse(tag) == null) throw new InvalidDataException("Invalid release tag.");
        return new Uri($"https://github.com/{Repo}/releases/download/{tag}/{Asset}");
    }
    // The exact asset URL under each accepted owner (GitHub reports the current owner in browser_download_url).
    internal static Uri[] AssetUris(string tag)
    {
        if (Parse(tag) == null) throw new InvalidDataException("Invalid release tag.");
        return Owners.Select(owner => new Uri($"https://github.com/{owner}/{RepoName}/releases/download/{tag}/{Asset}")).ToArray();
    }
    internal static Release? Select(string json, string installed)
    {
        var current = Parse("v" + installed) ?? throw new InvalidDataException("Invalid installed version.");
        using var doc = JsonDocument.Parse(json);
        Release? best = null;
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (item.GetProperty("draft").GetBoolean()) continue;
            var tag = item.GetProperty("tag_name").GetString() ?? "";
            var version = Parse(tag);
            if (version == null || version.Value.CompareTo(current) <= 0) continue;
            if (current.Preview == int.MaxValue && version.Value.Preview != int.MaxValue) continue;
            if (best != null && version.Value.CompareTo(Parse(best.Tag)!.Value) <= 0) continue;
            var assets = item.GetProperty("assets").EnumerateArray().Where(a => a.GetProperty("name").GetString() == Asset).ToArray();
            if (assets.Length != 1) continue;
            var a = assets[0];
            var digest = a.TryGetProperty("digest", out var d) ? d.GetString() : null;
            var size = a.GetProperty("size").GetInt64();
            var download = a.GetProperty("browser_download_url").GetString();
            if (!AssetUris(tag).Any(u => u.AbsoluteUri == download) ||
                digest == null || !Regex.IsMatch(digest, "^sha256:[0-9a-f]{64}$") || size <= 0 || size > MaxExe)
                throw new InvalidDataException("The release contains an invalid Windows asset or lacks its GitHub SHA-256 digest.");
            best = new(tag, digest[7..], size, item.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "");
        }
        return best;
    }
    internal static string? LatestPublished(string json, string installed)
    {
        var current = Parse("v"+installed) ?? throw new InvalidDataException("Invalid installed version.");
        using var doc=JsonDocument.Parse(json); string? latest=null;
        foreach(var item in doc.RootElement.EnumerateArray()) {
            if(item.GetProperty("draft").GetBoolean()) continue;
            var tag=item.GetProperty("tag_name").GetString()??""; var version=Parse(tag);
            if(version==null || current.Preview==int.MaxValue && version.Value.Preview!=int.MaxValue) continue;
            if(latest==null || version.Value.CompareTo(Parse(latest)!.Value)>0) latest=tag;
        }
        return latest;
    }
    internal static bool SafeRedirect(Uri url) => url.Scheme == "https" && url.IsDefaultPort && url.UserInfo == "" &&
        url.Host is "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com";
    // A download redirect may also be GitHub moving the exact same asset to the repository's other accepted owner.
    internal static bool SafeRedirect(Uri url, string tag) => SafeRedirect(url) || AssetUris(tag).Any(u => u.AbsoluteUri == url.AbsoluteUri);
    static readonly Regex FeedPath = new(@"^/(?:repos/(?:TechSavage1989|TechSavageWorks)/NetworkDiagramStudio|repositories/[0-9]+)/releases$", RegexOptions.CultureInvariant);
    // After a repository move the API answers the feed with 301 to /repositories/<id>/...; accept only that or an accepted owner's path.
    internal static bool SafeFeedRedirect(Uri url) => url.IsAbsoluteUri && url.Scheme == "https" && url.IsDefaultPort && url.UserInfo == "" &&
        url.Host == "api.github.com" && FeedPath.IsMatch(url.AbsolutePath) && (url.Query == "" || url.Query == Feed.Query) && url.Fragment == "";
    internal static void Verify(string file, Release release)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length != release.Size || stream.Length > MaxExe || !Convert.ToHexString(SHA256.HashData(stream)).Equals(release.Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The download failed SHA-256 or size verification.");
        stream.Position = 0;
        using var pe = new PEReader(stream);
        if (pe.PEHeaders.CoffHeader.Machine != Machine.Amd64 || pe.PEHeaders.PEHeader?.Subsystem != Subsystem.WindowsGui)
            throw new InvalidDataException("This asset is not a Windows x64 desktop executable.");
        var vi = FileVersionInfo.GetVersionInfo(file);
        if (vi.ProductName != "NetworkDiagramStudio" || vi.CompanyName != "TechSavage1989" || vi.ProductVersion?.Split('+')[0] != release.Tag[1..])
            throw new InvalidDataException("The executable identity or version is incorrect.");
    }
}

internal sealed class Updater : IDisposable
{
    readonly HttpClient http;
    readonly string cachePath;
    readonly string reportPath;
    string lastReport="No update check has completed in this session.";
    string httpStatus="Not requested";
    internal string Report => $"NetworkDiagramStudio update details\r\nInstalled version: {Policy.Current}\r\nRelease feed: {Policy.Feed}\r\n\r\n{lastReport}\r\n\r\nUpdates are checked at startup, every five minutes, and on return to the app after the focus cooldown. Download and installation are separate actions.";
    internal readonly string Staged;
    FeedCache cache = new(null, "", DateTimeOffset.MinValue);
    DateTimeOffset lastAttempt;
    int active, failures;
    internal Release? Offered { get; private set; }
    internal bool Downloaded { get; private set; }
    internal Updater(HttpMessageHandler? handler = null, string? storage = null)
    {
        storage ??= Policy.Home; Directory.CreateDirectory(storage);
        cachePath = Path.Combine(storage, "release-cache.json");
        reportPath = Path.Combine(storage, "last-update-check.txt");
        Staged = Path.Combine(storage, "updates", "candidate.exe");
        http = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(4) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NetworkDiagramStudio/" + Policy.Current);
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        try { if (File.Exists(cachePath) && new FileInfo(cachePath).Length < 3_000_000) cache = JsonSerializer.Deserialize<FeedCache>(File.ReadAllText(cachePath)) ?? cache; } catch (Exception e) when (e is IOException or JsonException) { }
        try { if(File.Exists(reportPath) && new FileInfo(reportPath).Length<32_000) lastReport="Previous check:\r\n"+File.ReadAllText(reportPath); } catch(IOException) { }
    }
    void Save() { File.WriteAllText(cachePath + ".tmp", JsonSerializer.Serialize(cache)); File.Move(cachePath + ".tmp", cachePath, true); }
    string Record(string message)
    {
        lastReport=$"Check time (UTC): {DateTimeOffset.UtcNow:u}\r\nInstalled at check: {Policy.Current}\r\nHTTP result: {httpStatus}\r\nResult: {message}";
        try{File.WriteAllText(reportPath,lastReport);}catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        return message;
    }
    internal async Task<string?> Check(TimeSpan cooldown, bool manual = false)
    {
        var now = DateTimeOffset.UtcNow;
        if (now < cache.Next && (!manual || cache.RateLimited)) { httpStatus="Not requested (retry pause)"; return Record($"Update checks paused until {cache.Next.LocalDateTime:t}. "+(cache.RateLimited?"GitHub requested this pause.":"An automatic retry is scheduled after a connection error. Check updates can retry now.")); }
        if (now - lastAttempt < cooldown || Interlocked.Exchange(ref active, 1) != 0) return null;
        lastAttempt = now;
        try
        {
            httpStatus="Waiting for release server";
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            using var response = await SendFeed(deadline.Token);
            httpStatus=((int)response.StatusCode)+" "+response.StatusCode;
            var next = DateTimeOffset.MinValue;
            if (response.Headers.RetryAfter is { } retry) next = retry.Date ?? now + (retry.Delta ?? TimeSpan.FromMinutes(5));
            if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && int.TryParse(remaining.FirstOrDefault(), out var n) && n <= 2 &&
                response.Headers.TryGetValues("X-RateLimit-Reset", out var reset) && long.TryParse(reset.FirstOrDefault(), out var unix))
                next = new[] { next, DateTimeOffset.FromUnixTimeSeconds(unix) }.Max();
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden) { cache = cache with { Next = next > now ? next : now.AddMinutes(15), RateLimited = true }; Save(); return Record($"GitHub limited this check. Retry after {cache.Next.LocalDateTime:t}."); }
            string body = cache.Body;
            if (response.StatusCode != HttpStatusCode.NotModified)
            {
                response.EnsureSuccessStatusCode(); await response.Content.LoadIntoBufferAsync(2_000_000).WaitAsync(deadline.Token); body = await response.Content.ReadAsStringAsync(deadline.Token);
            }
            var release = Policy.Select(body, Policy.Current);
            if (release?.Tag != Offered?.Tag || release?.Digest != Offered?.Digest) Downloaded = false;
            Offered = release;
            cache = new(response.Headers.ETag?.ToString() ?? (response.StatusCode == HttpStatusCode.NotModified ? cache.ETag : null), body, next, next > now);
            Save(); failures = 0;
            var published=Policy.LatestPublished(body,Policy.Current);
            return Record(release != null ? $"Installed {Policy.Current}  |  Available {release.Tag[1..]}" :
                published==null ? $"Installed {Policy.Current}. No newer release found. The feed contains no published release for this channel." :
                $"Installed {Policy.Current}. Latest published {published[1..]}. No newer release found."+
                (Policy.Parse("v"+Policy.Current)!.Value.CompareTo(Policy.Parse(published)!.Value)>0?" This build is ahead of the published feed.":""));
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidOperationException or JsonException or TaskCanceledException or KeyNotFoundException or ArgumentException)
        {
            cache = cache with { Next = now.AddMinutes(Math.Min(60, 1 << Math.Min(++failures, 6))), RateLimited = false }; Save();
            httpStatus="Request failed: "+httpStatus;
            return Record("Could not check for updates. "+(e is TaskCanceledException?"The release server did not respond within 25 seconds. Try Check updates again.":e.Message));
        }
        finally { Volatile.Write(ref active, 0); }
    }
    // Redirects are not followed automatically; follow at most MaxFeedRedirects validated API redirects (repository move).
    async Task<HttpResponseMessage> SendFeed(CancellationToken token)
    {
        Uri url = Policy.Feed;
        for (int hop = 0; ; hop++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (cache.Body.Length > 0 && System.Net.Http.Headers.EntityTagHeaderValue.TryParse(cache.ETag, out var etag)) req.Headers.IfNoneMatch.Add(etag);
            var response = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token);
            if (response.StatusCode is not (HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect)) return response;
            var location = response.Headers.Location;
            httpStatus=((int)response.StatusCode)+" "+response.StatusCode;
            response.Dispose();
            if (hop >= Policy.MaxFeedRedirects) throw new HttpRequestException("Too many release feed redirects.");
            if (location == null) throw new HttpRequestException("Unexpected release feed redirect.");
            var next = location.IsAbsoluteUri ? location : new Uri(url, location);
            if (!Policy.SafeFeedRedirect(next)) throw new HttpRequestException("Unexpected release feed redirect.");
            url = next;
        }
    }
    internal async Task Download(IProgress<int> progress)
    {
        var release = Offered ?? throw new InvalidOperationException("Check for updates first.");
        if (Interlocked.Exchange(ref active, 1) != 0) throw new InvalidOperationException("An update operation is already running.");
        Directory.CreateDirectory(Path.GetDirectoryName(Staged)!);
        string work = Staged + ".partial";
        try
        {
            Uri url = Policy.AssetUri(release.Tag);
            for (int hop = 0; hop < 4; hop++)
            {
                using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                if ((int)response.StatusCode is >= 300 and < 400)
                {
                    if (response.Headers.Location is not { IsAbsoluteUri:true } redir || !Policy.SafeRedirect(redir, release.Tag)) throw new InvalidDataException("Unexpected download redirect.");
                    url = redir; continue;
                }
                response.EnsureSuccessStatusCode();
                await using (var source = await response.Content.ReadAsStreamAsync())
                await using (var dest = new FileStream(work, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true))
                {
                    byte[] buffer = new byte[65536]; long count = 0; int read;
                    httpStatus="Waiting for release server";
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(5));
                    while ((read = await source.ReadAsync(buffer, deadline.Token)) > 0)
                    {
                        count += read; if (count > release.Size) throw new InvalidDataException("Unexpected download size.");
                        await dest.WriteAsync(buffer.AsMemory(0, read), deadline.Token); progress.Report((int)(100 * count / release.Size));
                    }
                }
                await Task.Run(() => Policy.Verify(work, release)); File.Move(work, Staged, true); Downloaded = true; return;
            }
            throw new InvalidDataException("Too many download redirects.");
        }
        finally { if (File.Exists(work)) File.Delete(work); Volatile.Write(ref active, 0); }
    }
    public void Dispose() => http.Dispose();
}
