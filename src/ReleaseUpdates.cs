using BetterAstralParty.Observability;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SemVersion = SemanticVersioning.Version;
using BetterAstralParty.Updating;

namespace BetterAstralParty;

// The private authentication implementation is deliberately absent. Never reuse connector credentials.
internal interface IReleaseAuthentication
{
    // Nonsecret account/session identity from memory only; never block or refresh credentials here.
    string CacheIdentity { get; }
    bool TryAuthorize(HttpRequestMessage request);
}

internal enum ReleaseChannel { Stable = 0, Beta = 1, PreRelease = 2 }
internal enum ReleaseUpdateStatus
{
    NotConfigured, NotChecked, Checking, UpToDate, Available, AuthenticationRequired,
    AccessUnavailable, RateLimited, Failed, Stale, Incomplete, Cancelled, RetryWaiting
}
// Why a release has no automatic update: Missing only when it read cleanly, its installation ZIP is uploaded and an
// update file is absent (ManualInstallPlan announces a manual install); every other gap is Unreadable and announces nothing.
internal enum ReleaseUpdateFiles { Complete, Missing, Unreadable }
internal sealed record ReleaseUpdate(string Version, string Title, string Notes, Uri Page)
{
    internal ReleaseUpdateFiles UpdateFiles { get; init; }
    internal bool Beta { get; init; }
    internal bool GitHubPrerelease { get; init; }
    internal long ReleaseId { get; init; }
    internal long ZipAssetId { get; init; }
    internal long DescriptorAssetId { get; init; }
    internal long SignatureAssetId { get; init; }
    internal string Repository { get; init; } = "";
    internal long RepositoryId { get; init; }
    internal string FeedChannel { get; init; } = "";
    internal int Generation { get; init; }
    internal bool TransitionCandidate { get; init; }
    internal Updating.UpdateDownloadRequest? DownloadRequest(string current, ReleaseChannel channel, ChannelTransitionIntent? transition = null)
    {
        if (RepositoryId > 0 && (!ReleaseFeedPolicy.SupportsAutomaticSource(current)
            || !ReleaseFeedPolicy.SupportsAutomaticTarget(Version, channel.ToString()))) return null;
        if (ReleaseId <= 0 || ZipAssetId <= 0 || DescriptorAssetId <= 0 || SignatureAssetId <= 0) return null;
        if (channel == ReleaseChannel.Stable && Beta || channel == ReleaseChannel.PreRelease && !GitHubPrerelease && Beta) return null;
        if (TransitionCandidate && transition == null) return null;
        // A production feed fixes both repository and channel; repositories are never merged here.
        var repository = Repository.Length == 0 ? "TSM701/BetterAstralParty" : Repository;
        var actualChannel = FeedChannel.Length == 0 ? channel == ReleaseChannel.PreRelease ? "PreRelease" : Beta ? "Beta" : "Stable" : FeedChannel;
        if (FeedChannel.Length != 0 && actualChannel != channel.ToString()) return null;
        return new(new Updating.UpdateContext(repository, actualChannel, current, Version, ReleaseId, ZipAssetId, Updating.UpdateTrust.PlatformId, repositoryId: RepositoryId, transition: transition), DescriptorAssetId, SignatureAssetId);
    }
    internal Updating.UpdateDownloadRequest? ProposalRequest(string current)
        => ReleaseFeedPolicy.IsChannel(FeedChannel) && RepositoryId > 0 && ReleaseId > 0 && ZipAssetId > 0 && DescriptorAssetId > 0 && SignatureAssetId > 0
        && ReleaseFeedPolicy.SupportsAutomaticSource(current) && ReleaseFeedPolicy.SupportsAutomaticTarget(Version, FeedChannel)
        ? new(new UpdateContext(Repository, FeedChannel, current, Version, ReleaseId, ZipAssetId, UpdateTrust.PlatformId, repositoryId: RepositoryId), DescriptorAssetId, SignatureAssetId) : null;
}
internal sealed record ReleaseUpdateResult(ReleaseUpdateStatus Status, ReleaseUpdate? Release = null,
    DateTimeOffset? CheckedAt = null, ReleaseUpdateStatus? Failure = null, DateTimeOffset? RetryAt = null);

// Main-thread-owned state; workers return immutable results and private page snapshots only.
internal sealed class ReleaseUpdates : IDisposable
{
    internal const int MaxBytes = 1024 * 1024, MaxNotes = 4096;
    private sealed record Page(byte[] Body, string? ETag);
    private sealed record Scan(ReleaseUpdateResult Result, Page? Page = null);
    private sealed record Pending(Task<Scan> Task, CancellationTokenSource Cancellation, int Generation, string Identity);
    private sealed class CheckFailure : Exception
    {
        internal readonly ReleaseUpdateStatus Status;
        internal readonly DateTimeOffset? RetryAt;
        internal CheckFailure(ReleaseUpdateStatus status, DateTimeOffset? retryAt = null)
        { Status = status; RetryAt = retryAt; }
    }
    private readonly string _current;
    private string _repository;
    private Uri _endpoint;
    private ReleaseFeed? _feed;
    private readonly TimeSpan _timeout;
    private HttpClient? _client;
    private HttpClient? _ownedClient;
    private IReleaseAuthentication? _authentication;
    private string _identity = "";
    private Page? _page;
    private Pending? _pending;
    private ReleaseUpdateResult? _lastSuccess;
    private readonly Dictionary<ReleaseChannel, DateTimeOffset> _lastStarted = new();
    private readonly Dictionary<ReleaseChannel, (string Identity, Scan Scan)> _channelCache = new();
    private DateTimeOffset _retryAt = DateTimeOffset.MinValue;
    private long _serverRetryTicks;
    private int _generation;
    private bool _disposed;
    private bool _menuWasAvailable, _autoDue = true;
    private bool _transitionScan;
    private string? _installedChannel;
    private bool _channelRefresh;
    private readonly HashSet<string> _notifiedVersions = new(StringComparer.Ordinal);
    internal ReleaseChannel Channel { get; private set; }
    // Safe mode never leaves its first screen, so the home-entry trigger fires once; it asks again on this interval
    // (after a failure, or once the ten-minute freshness of a success has passed). Null keeps the home-entry trigger only.
    internal TimeSpan? RepeatEvery { get; set; }
    internal ReleaseUpdateResult Result { get; private set; } = new(ReleaseUpdateStatus.NotConfigured);
    internal string? NotificationVersion { get; private set; }
    internal int Revision { get; private set; }
    internal int Generation => _generation;
    internal bool TransitionCheckPending => _transitionScan;
    internal string FeedIdentity => _feed?.Identity ?? _repository;
    internal ReleaseFeed? Feed => _feed;
    internal void InstalledChannel(string? channel)
    {
        channel = channel != null && ReleaseFeedPolicy.IsChannel(channel) ? channel : null;
        if (_disposed || _installedChannel == channel) return;
        _installedChannel = channel; Clear(); _channelCache.Clear(); _channelRefresh = true;
        Set(ReadyState());
    }
    internal bool CurrentRelease(ReleaseUpdate release) => !_disposed && Result.Status == ReleaseUpdateStatus.Available
        && Result.Release is { } current && current.Generation == _generation && release.Generation == _generation
        && release.FeedChannel == Channel.ToString() && release.Repository == current.Repository && release.RepositoryId == current.RepositoryId
        && release.FeedChannel == current.FeedChannel && release.Version == current.Version && release.ReleaseId == current.ReleaseId
        && release.ZipAssetId == current.ZipAssetId && release.DescriptorAssetId == current.DescriptorAssetId && release.SignatureAssetId == current.SignatureAssetId;

    // The identical release found again by a newer scan: a channel-switch review survives such refreshes.
    internal bool SameRelease(ReleaseUpdate release) => !_disposed && Result.Status == ReleaseUpdateStatus.Available
        && Result.Release is { } current && release.FeedChannel == Channel.ToString() && release.Repository == current.Repository
        && release.RepositoryId == current.RepositoryId && release.FeedChannel == current.FeedChannel && release.Version == current.Version
        && release.ReleaseId == current.ReleaseId && release.ZipAssetId == current.ZipAssetId
        && release.DescriptorAssetId == current.DescriptorAssetId && release.SignatureAssetId == current.SignatureAssetId;

    // Only the newest 30: each release adds about 14 KB, so the whole list would outgrow MaxBytes and stop every check.
    private static Uri ListEndpoint(string repository) => new("https://api.github.com/repos/" + repository + "/releases?per_page=30");

    internal ReleaseUpdates(string current, string repository, HttpClient? client = null,
        IReleaseAuthentication? authentication = null, TimeSpan? timeout = null)
    {
        if (!TryVersion(current, out _)) throw new ArgumentException("Invalid current version", nameof(current));
        if (!Regex.IsMatch(repository, @"\A[A-Za-z0-9_.-]{1,100}/[A-Za-z0-9_.-]{1,100}\z"))
            throw new ArgumentException("Invalid repository", nameof(repository));
        _current = current; _repository = repository;
        _endpoint = ListEndpoint(repository);
        _timeout = timeout ?? TimeSpan.FromSeconds(15);
        Configure(client, authentication);
    }

    internal ReleaseUpdates(string current, ReleaseFeed feed, HttpClient? client = null, IReleaseAuthentication? authentication = null, TimeSpan? timeout = null)
        : this(current, feed.Repository, client, null, timeout)
    {
        _feed = feed; Channel = feed.Channel == "Beta" ? ReleaseChannel.Beta : feed.Channel == "PreRelease" ? ReleaseChannel.PreRelease : ReleaseChannel.Stable; Configure(client, authentication);
    }
    // Public channels are anonymous; Beta uses only the memory provider on a verified private identity.
    internal static ReleaseUpdates Production(string current, string repository, IReleaseAuthentication? authentication = null)
        => Production(current, repository == ReleaseFeedPolicy.StableRepository ? ReleaseChannel.Stable
            : repository == ReleaseFeedPolicy.BetaRepository ? ReleaseChannel.Beta : throw new ArgumentException("Unknown production repository"), authentication);
    internal static ReleaseUpdates Production(string current, ReleaseChannel channel = ReleaseChannel.Stable, IReleaseAuthentication? authentication = null)
    {
        var client = ReleaseHttpClient.Create();
        try
        {
            var updates = new ReleaseUpdates(current, ReleaseFeedPolicy.For(channel.ToString()), client, authentication);
            updates._ownedClient = client;
            return updates;
        }
        catch { client.Dispose(); throw; }
    }
    internal void ConfigureAuthentication(IReleaseAuthentication? authentication)
    {
        if (_disposed) return;
        if (_ownedClient == null) throw new InvalidOperationException("A production transport is required");
        _channelCache.Remove(ReleaseChannel.Beta); // Signing out on a public channel must retire hidden Beta metadata too.
        if (_feed is { RequiresAuthentication: false }) { _authentication = authentication; return; }
        Configure(_ownedClient, authentication);
    }
    // Injected clients are controlled fixtures only. A production instance cannot replace its transport.
    internal void Configure(HttpClient? client, IReleaseAuthentication? authentication)
    {
        if (_disposed) return;
        if (_ownedClient != null && !ReferenceEquals(client, _ownedClient))
            throw new InvalidOperationException("The production transport cannot be replaced");
        Clear(); _channelCache.Clear(); _client = client; _authentication = authentication;
        var previousIdentity = _identity;
        _identity = AuthIdentity;
        if (previousIdentity != _identity) _notifiedVersions.Clear();
        Set(ReadyState());
    }
    private bool Configured => !_disposed && _client != null && _identity.Length != 0
        && (_feed == null || _feed.Configured && ReleaseFeedPolicy.SupportsAutomaticSource(_current))
        && (_feed is { RequiresAuthentication: false } || _authentication != null);
    private ReleaseUpdateResult ReadyState() => !Configured ? new(ReleaseUpdateStatus.NotConfigured)
        : _retryAt != DateTimeOffset.MinValue ? new(ReleaseUpdateStatus.RateLimited, RetryAt: _retryAt)
        : new(ReleaseUpdateStatus.NotChecked);
    private string AuthIdentity
    {
        get { if (_feed is { RequiresAuthentication: false }) return _feed.AnonymousIdentity;
            try { var value = _authentication?.CacheIdentity ?? ""; return value.Length <= 256 ? value : ""; } catch { return ""; } }
    }
    internal void SetChannel(ReleaseChannel channel)
    {
        if (_disposed) return;
        if (Channel == channel) return;
        Channel = channel; Clear();
        if (_feed != null) { _feed = ReleaseFeedPolicy.For(channel.ToString()); _repository = _feed.Repository;
            _endpoint = ListEndpoint(_repository); _identity = AuthIdentity; }
        _channelRefresh = true;
        if (_channelCache.TryGetValue(channel, out var cached) && cached.Identity == _identity)
        {
            _page = cached.Scan.Page;
            _lastSuccess = cached.Scan.Result with { Release = cached.Scan.Result.Release is { } release ? release with { Generation = _generation } : null };
        }
        SyncBackoff();
        Set(_retryAt != DateTimeOffset.MinValue ? ReadyState() : _lastSuccess ?? ReadyState());
    }
    internal void CheckTransition(DateTimeOffset now)
    {
        if (_feed is not { Configured: true }) return;
          Clear(); Set(ReadyState()); _transitionScan = true; Check(now);
    }
    private void SyncIdentity()
    {
        var identity = AuthIdentity;
        if (identity == _identity) return;
        Clear(); _channelCache.Clear(); _identity = identity; _notifiedVersions.Clear();
        Set(ReadyState());
    }
    private void Clear()
    {
        StopPending(); _page = null; _lastSuccess = null;
        NotificationVersion = null; _autoDue = true; _transitionScan = _channelRefresh = false;
        // Per-channel cooldown survives account/provider changes; server/IP backoff remains shared.
    }
    private void StopPending()
    {
        var pending = _pending; _pending = null; // Detach before cancellation can call back.
        _generation++;
        if (pending == null) return;
        try { pending.Cancellation.Cancel(); } catch { }
        try { pending.Cancellation.Dispose(); } catch { }
    }
    private void Set(ReleaseUpdateResult result)
    {
        if (Result == result) return;
        Result = result; Revision++;
    }
    internal void Cancel()
    {
        if (_pending == null) return;
        StopPending(); _channelCache.Remove(Channel); Set(Failure(ReleaseUpdateStatus.Cancelled));
    }
    internal void Tick(DateTimeOffset now, bool menuAvailable)
    {
        Poll();
        if (menuAvailable && !_menuWasAvailable) _autoDue = true;
        _menuWasAvailable = menuAvailable;
        if (RepeatEvery is { } every && menuAvailable && _pending == null && now >= _lastStarted.GetValueOrDefault(Channel, DateTimeOffset.MinValue) + every) _autoDue = true;
        if (!menuAvailable || !_autoDue || !Configured || _pending != null) return;
        // A queued manual check must not be lost to the home freshness cache.
        var deferred = Result.RetryAt != null;
        _autoDue = false;
        Check(now, manual: deferred || _channelRefresh); // Channel refresh must not be swallowed by home freshness.
    }
    internal void AcknowledgeNotification()
    {
        if (NotificationVersion == null) return;
        NotificationVersion = null; Revision++;
    }
    internal void FrameFailed()
    {
        StopPending(); _channelCache.Remove(Channel); _autoDue = false; NotificationVersion = null;
        Set(Failure(ReleaseUpdateStatus.Failed));
    }
    internal void Check(DateTimeOffset now, bool manual = true)
    {
        if (_disposed) return;
        SyncIdentity();
        SyncBackoff();
        if (!Configured) { Set(new(ReleaseUpdateStatus.NotConfigured)); return; }
        if (_pending != null) return;
        // Ten minutes, so a return home after a match finds a release published meanwhile.
        if (!manual && _lastSuccess?.CheckedAt is { } checkedAt && now < checkedAt.AddMinutes(10)) return;
        var cooldown = _lastStarted.GetValueOrDefault(Channel, DateTimeOffset.MinValue).AddSeconds(60);
        var due = _retryAt > cooldown ? _retryAt : cooldown;
        if (now < due)
        {
            _autoDue = true;
            Set(_channelRefresh && now >= _retryAt && _lastSuccess != null ? _lastSuccess
                : Failure(now < _retryAt ? ReleaseUpdateStatus.RateLimited : ReleaseUpdateStatus.RetryWaiting, due));
            return;
        }
        var cancellation = new CancellationTokenSource(_timeout);
        var token = cancellation.Token;
        var page = _page;
        var client = _client!; var authentication = _feed is { RequiresAuthentication: false } ? null : _authentication;
        var feed = _feed; var repository = _repository; var endpoint = _endpoint; var generation = _generation;
        var transitionScan = _transitionScan || feed != null && _installedChannel != null && _installedChannel != feed.Channel;
        var channel = Channel; var identity = _identity; var installedChannel = _installedChannel;
        _channelCache.Remove(Channel); // An interrupted newer scan must not resurrect an older success as current.
        _lastStarted[Channel] = now; _autoDue = false; _transitionScan = _channelRefresh = false;
        _pending = new(Task.Run(() => ReadAsync(client, authentication, page, channel, repository, endpoint, feed, generation, transitionScan, installedChannel, now, token)),
            cancellation, _generation, identity);
        Set(new(ReleaseUpdateStatus.Checking));
    }
    internal void Poll()
    {
        if (_disposed) return;
        SyncBackoff();
        SyncIdentity();
        var pending = _pending;
        if (pending == null || !pending.Task.IsCompleted) return;
        _pending = null;
        Scan scan;
        try { scan = pending.Task.GetAwaiter().GetResult(); } // Already completed; never waits for I/O.
        catch { FrameFailed(); return; }
        finally { try { pending.Cancellation.Dispose(); } catch { } }
        if (pending.Generation != _generation || pending.Identity != _identity) return;
        var result = scan.Result;
        if (scan.Page != null)
        {
            _page = scan.Page; _lastSuccess = result; _retryAt = DateTimeOffset.MinValue; SyncBackoff(); Set(result);
            if (result.Release?.TransitionCandidate != true) _channelCache[Channel] = (_identity, scan);
            else _channelCache.Remove(Channel);
            // A channel-switch candidate is confirmed in the settings, never announced as a new version (no red point).
            if (result.Release is { TransitionCandidate: false } release)
            {
                if (_notifiedVersions.Add(VersionKey(release.Version)) || NotificationVersion != null) NotificationVersion = release.Version;
            }
            else NotificationVersion = null;
        }
        else
        {
            _channelCache.Remove(Channel);
            if (result.Status is ReleaseUpdateStatus.NotConfigured or ReleaseUpdateStatus.AuthenticationRequired or ReleaseUpdateStatus.AccessUnavailable)
            { _page = null; _lastSuccess = null; NotificationVersion = null; }
            _retryAt = result.RetryAt ?? DateTimeOffset.MinValue; SyncBackoff();
            Set(Failure(result.Status, result.RetryAt));
        }
    }
    private ReleaseUpdateResult Failure(ReleaseUpdateStatus status, DateTimeOffset? retryAt = null) =>
        _lastSuccess == null ? new(status, RetryAt: retryAt)
            : new(ReleaseUpdateStatus.Stale, _lastSuccess.Release, _lastSuccess.CheckedAt, status, retryAt);

    private void SyncBackoff()
    {
        var ticks = Interlocked.Read(ref _serverRetryTicks);
        if (ticks > _retryAt.UtcDateTime.Ticks) _retryAt = new DateTimeOffset(ticks, TimeSpan.Zero);
    }
    private void RememberBackoff(DateTimeOffset? retryAt)
    {
        if (retryAt == null) return;
        var ticks = retryAt.Value.UtcDateTime.Ticks;
        var previous = Interlocked.Read(ref _serverRetryTicks);
        while (ticks > previous)
        {
            var actual = Interlocked.CompareExchange(ref _serverRetryTicks, ticks, previous);
            if (actual == previous) break;
            previous = actual;
        }
    }

    private async Task<Scan> ReadAsync(HttpClient client, IReleaseAuthentication? authentication,
        Page? cached, ReleaseChannel channel, string repository, Uri endpoint, ReleaseFeed? feed, int generation, bool transitionScan, string? installedChannel, DateTimeOffset now, CancellationToken token)
    {
        var diagnosticOperation = DiagnosticOperation.New();
        DiagnosticHub.Stage(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticOutcome.Begin, diagnosticOperation);
        try
        {
            if (feed != null) {
                var proof = await ReadPageAsync(client, authentication, ReleaseFeedTransport.IdentityEndpoint(feed), null,
                    ReleaseFeedTransport.MaxRepositoryBytes, feed, now, token).ConfigureAwait(false);
                try { ReleaseFeedTransport.VerifyIdentity(proof.Body, feed); }
                catch { throw new CheckFailure(ReleaseUpdateStatus.AccessUnavailable); }
            }
            var page = await ReadPageAsync(client, authentication, endpoint, cached, MaxBytes, feed, now, token).ConfigureAwait(false);
            var collected = Parse(page.Body, repository).Select(release => feed == null ? release : release with
                { Repository = feed.Repository, RepositoryId = feed.RepositoryId, FeedChannel = feed.Channel, Generation = generation }).ToList();
            token.ThrowIfCancellationRequested();
            var eligible = feed == null ? collected : collected.Where(release => ReleaseFeedPolicy.SupportsAutomaticTarget(release.Version, feed.Channel));
            var release = transitionScan ? Select(eligible, "0.0.0", channel) : Select(eligible, _current, channel);
            if (release != null && transitionScan && TryVersion(release.Version, out var target) && TryVersion(_current, out var current) && target.CompareTo(current) <= 0)
                // Stable and Pre-release share one public release; the same version there is the installed build, not a switch target.
                release = target.CompareTo(current) == 0 && feed?.Channel is ("Stable" or "PreRelease") && installedChannel is ("Stable" or "PreRelease")
                    ? null : release with { TransitionCandidate = true };
            DiagnosticHub.Stage(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticOutcome.Completed, diagnosticOperation);
            return new(new(release == null ? ReleaseUpdateStatus.UpToDate : ReleaseUpdateStatus.Available, release, now), page);
        }
        catch (CheckFailure failure) { RememberBackoff(failure.RetryAt); DiagnosticHub.Failure(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticHub.CodeForStatus(failure.Status.ToString()), failure, operation: diagnosticOperation); return new(new(failure.Status, RetryAt: failure.RetryAt)); }
        catch (OperationCanceledException ex) {
            if (token.IsCancellationRequested) DiagnosticHub.Stage(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticOutcome.Cancelled, diagnosticOperation);
            else DiagnosticHub.Failure(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticCode.Unknown, ex, operation: diagnosticOperation);
            return new(new(ReleaseUpdateStatus.Failed));
        }
        catch (Exception ex) { DiagnosticHub.Failure(DiagnosticFeature.ReleaseCheck, DiagnosticPhase.ReleaseMetadata, DiagnosticCode.Unknown, ex, operation: diagnosticOperation); return new(new(ReleaseUpdateStatus.Failed)); } // Do not expose server bodies/credentials in errors.
    }
    private async Task<Page> ReadPageAsync(HttpClient client, IReleaseAuthentication? authentication,
        Uri uri, Page? cached, int limit, ReleaseFeed? feed, DateTimeOffset now, CancellationToken token)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("BetterAstralParty-UpdateCheck/" + _current);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            request.Headers.Add("X-GitHub-Api-Version", "2026-03-10");
            if (attempt == 0 && !string.IsNullOrEmpty(cached?.ETag)) request.Headers.TryAddWithoutValidation("If-None-Match", cached.ETag);
            if (!ReleaseFeedTransport.Authorize(request, authentication, feed)) throw new CheckFailure(ReleaseUpdateStatus.NotConfigured);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (response.RequestMessage?.RequestUri is { } actual && actual != uri)
                throw new CheckFailure(ReleaseUpdateStatus.Failed);
            if (response.StatusCode == HttpStatusCode.NotModified)
            {
                if (attempt == 0 && cached?.ETag != null) return cached with { ETag = response.Headers.ETag?.ToString() ?? cached.ETag };
                if (attempt == 0) continue; // A 304 without an exact cached representation cannot mean up to date.
                throw new CheckFailure(ReleaseUpdateStatus.Failed);
            }
            var limited = response.StatusCode == HttpStatusCode.TooManyRequests
                || response.StatusCode == HttpStatusCode.Forbidden &&
                    (response.Headers.RetryAfter != null || response.Headers.TryGetValues("X-RateLimit-Remaining", out var remainingValues) && remainingValues.Contains("0"));
            if (limited) throw new CheckFailure(ReleaseUpdateStatus.RateLimited, RetryAt(response, now));
            if (response.StatusCode == HttpStatusCode.Unauthorized) throw new CheckFailure(ReleaseUpdateStatus.AuthenticationRequired);
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound) throw new CheckFailure(ReleaseUpdateStatus.AccessUnavailable);
            if (response.StatusCode != HttpStatusCode.OK) throw new CheckFailure(ReleaseUpdateStatus.Failed);
            if (response.Content.Headers.ContentLength > limit) throw new CheckFailure(ReleaseUpdateStatus.Failed);
            using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var body = new MemoryStream();
            var buffer = new byte[8192];
            int count;
            while ((count = await stream.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) != 0)
            {
                if (body.Length + count > limit) throw new CheckFailure(ReleaseUpdateStatus.Failed);
                body.Write(buffer, 0, count);
            }
            return new(body.ToArray(), response.Headers.ETag?.ToString());
        }
        throw new CheckFailure(ReleaseUpdateStatus.Failed);
    }
    private static DateTimeOffset RetryAt(HttpResponseMessage response, DateTimeOffset now)
    {
        var retry = response.Headers.RetryAfter?.Date;
        if (response.Headers.RetryAfter?.Delta is { } delta) retry = now.AddSeconds(Math.Clamp(delta.TotalSeconds, 1, 86400));
        if (retry == null && response.Headers.TryGetValues("X-RateLimit-Reset", out var reset)
            && long.TryParse(reset.FirstOrDefault(), out var unix) && unix is >= 0 and <= 253402300799)
            retry = DateTimeOffset.FromUnixTimeSeconds(unix);
        var next = retry is { } time && time > now ? time : now.AddSeconds(60);
        return next > now.AddDays(1) ? now.AddDays(1) : next;
    }

    // One release's key for the notices: the bare version without a v or build metadata.
    internal static string VersionKey(string version) => (version.StartsWith('v') ? version[1..] : version).Split('+')[0];
    internal static bool TryVersion(string tag, out SemVersion version)
    {
        version = null!;
        if (tag.Length is 0 or > 128) return false;
        // The existing library also strips v itself; enforce exactly one prefix and no whitespace here.
        var value = tag.StartsWith('v') ? tag[1..] : tag;
        return value.Length != 0 && value[0] is >= '0' and <= '9'
            && value.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '.' or '-' or '+')
            && SemVersion.TryParse(value, false, out version);
    }
    internal static ReleaseUpdate[] Parse(byte[] body, string repository)
    {
        if (body.Length > MaxBytes) throw new InvalidDataException("Release response too large");
        using var json = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = 16 });
        if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength() > 100)
            throw new InvalidDataException("Invalid release list");
        var releases = new List<ReleaseUpdate>();
        foreach (var item in json.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False
                || !item.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) continue;
            string Text(string key) => item.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString()! : "";
            var tag = Text("tag_name");
            if (!TryVersion(tag, out var version) || !TryReleasePage(Text("html_url"), repository, out var page, tag)) continue;
            // Keep release eligibility flags out of untrusted display strings.
            var beta = prerelease.ValueKind == JsonValueKind.True || version.IsPreRelease || version.Major == 0;
            var (assets, files) = Assets(item, tag);
            releases.Add(new(tag, PlainText(Text("name"), 160), PlainText(Text("body"), MaxNotes), page!)
            { Beta = beta, GitHubPrerelease = prerelease.ValueKind == JsonValueKind.True, ReleaseId = assets[0], ZipAssetId = assets[1], DescriptorAssetId = assets[2], SignatureAssetId = assets[3], UpdateFiles = files });
        }
        return releases.ToArray();
    }
    private static (long[] Ids, ReleaseUpdateFiles Files) Assets(JsonElement item, string tag)
    {
        var result = new long[4];
        if (!item.TryGetProperty("id", out var release) || release.ValueKind != JsonValueKind.Number || !release.TryGetInt64(out var releaseId) || releaseId <= 0
            || !item.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array || assets.GetArrayLength() > 16) return (result, ReleaseUpdateFiles.Unreadable);
        var assetVersion = tag.StartsWith('v') ? tag[1..] : tag;
        var names = new[] { "BetterAstralParty-" + assetVersion + "-update.zip", ReleaseFeedPolicy.UpdateManifestAsset, ReleaseFeedPolicy.UpdateSignatureAsset };
        var install = "BetterAstralParty-" + assetVersion + "-install.zip";
        var ids = new HashSet<long>();
        bool uploading = false; long installId = 0; var installs = 0; var installReady = false;
        static bool Uploaded(JsonElement asset) => asset.TryGetProperty("state", out var state) && state.ValueKind == JsonValueKind.String && state.GetString() == "uploaded";
        foreach (var asset in assets.EnumerateArray()) {
            if (asset.ValueKind != JsonValueKind.Object || !asset.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String) continue;
            // The installation ZIP only decides Missing; it never changes what an automatic update reads.
            if (name.GetString() == install)
            {
                installs++;
                installReady = asset.TryGetProperty("id", out var zip) && zip.ValueKind == JsonValueKind.Number && zip.TryGetInt64(out installId) && installId > 0 && Uploaded(asset)
                    && asset.TryGetProperty("size", out var size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt64(out var bytes) && bytes > 0;
                continue;
            }
            var index = Array.IndexOf(names, name.GetString()); if (index < 0) continue;
            if (!asset.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number || !id.TryGetInt64(out var value) || value <= 0 || result[index + 1] != 0 || !ids.Add(value)) return (new long[4], ReleaseUpdateFiles.Unreadable);
            result[index + 1] = value; uploading |= !Uploaded(asset);
        }
        if (result.Skip(1).All(value => value != 0)) { result[0] = releaseId; return (result, ReleaseUpdateFiles.Complete); }
        // An update file still uploading, or no uploaded installation ZIP to point at, is nothing certain to announce.
        var missing = installs == 1 && installReady && !ids.Contains(installId) && !uploading;
        return (new long[4], missing ? ReleaseUpdateFiles.Missing : ReleaseUpdateFiles.Unreadable);
    }
    internal static ReleaseUpdate? Select(IEnumerable<ReleaseUpdate> releases, string current, ReleaseChannel channel)
    {
        if (!TryVersion(current, out var installed)) throw new ArgumentException("Invalid current version");
        ReleaseUpdate? selected = null; SemVersion? highest = null;
        foreach (var release in releases)
        {
            if (!TryVersion(release.Version, out var version) || version.CompareTo(installed) <= 0
                || channel == ReleaseChannel.Stable && (release.Beta || version.Major == 0 || version.IsPreRelease)
                // Pre-release follows flagged releases and newer full releases; unflagged suffixes and 0.x never qualify.
                || channel == ReleaseChannel.PreRelease && !release.GitHubPrerelease && release.Beta) continue;
            if (highest != null && version.CompareTo(highest) <= 0) continue;
            highest = version; selected = release;
        }
        return selected;
    }
    internal static string PlainText(string value, int limit)
    {
        var text = new StringBuilder();
        foreach (var c in value)
        {
            if (text.Length >= limit) break;
            if (c == '\r' || char.IsControl(c) && c is not ('\n' or '\t') || c is >= '\u202a' and <= '\u202e' or >= '\u2066' and <= '\u2069') continue;
            text.Append(c);
        }
        if (text.Length != 0 && char.IsHighSurrogate(text[^1])) text.Length--;
        return text.ToString();
    }
    // The notes window stays literal (UBB off); this only drops the Markdown marks release bodies use and keeps the
    // section in the mod's language, since every public body has "## 한국어" and "## English" sections. The closing
    // sentence on which ZIP to download (user-decided 2026-12-12) means nothing to an in-game update, so it goes too,
    // except in the manual install window, where it names the exact ZIP to download.
    internal static string DisplayNotes(string notes, bool korean, bool installLine = false)
    {
        var lines = notes.Split('\n');
        var start = Array.FindIndex(lines, line => line.Trim() == (korean ? "## 한국어" : "## English"));
        if (start >= 0)
        {
            var end = Array.FindIndex(lines, start + 1, line => line.StartsWith("## ", StringComparison.Ordinal));
            lines = lines[(start + 1)..(end < 0 ? lines.Length : end)];
        }
        var text = string.Join("\n", lines.Where(line => installLine || !line.StartsWith("설치할 때는 `", StringComparison.Ordinal)
            && !line.StartsWith("To install, download only `", StringComparison.Ordinal)).Select(line => NoteHeading.Replace(line, "")));
        return NoteLink.Replace(text.Replace("`", ""), "$1").Trim();
    }
    private static readonly Regex NoteHeading = new(@"^#{1,6} ", RegexOptions.CultureInvariant),
        NoteLink = new(@"!?\[([^\]\n]*)\]\([^)\s]*\)", RegexOptions.CultureInvariant);
    internal static bool TryReleasePage(string value, string repository, out Uri? uri, string? tag = null)
    {
        uri = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed) || parsed.Scheme != "https" || parsed.Host != "github.com"
            || !parsed.IsDefaultPort || parsed.UserInfo.Length != 0 || parsed.Query.Length != 0 || parsed.Fragment.Length != 0) return false;
        var path = Uri.UnescapeDataString(parsed.AbsolutePath);
        var prefix = "/" + repository + "/releases/tag/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        var releaseTag = path[prefix.Length..];
        if (!TryVersion(releaseTag, out _) || tag != null && releaseTag != tag) return false;
        uri = parsed; return true;
    }
    internal Uri RepositoryPage => new("https://github.com/" + ReleaseFeedPolicy.For(Channel.ToString()).Repository + "/releases");
    internal bool TryDownloadPage(out Uri? page)
    {
        SyncIdentity(); page = null;
        return (Result.Status is ReleaseUpdateStatus.Available or ReleaseUpdateStatus.Stale) && Result.Release is { } release
            && TryReleasePage(release.Page.AbsoluteUri, _repository, out page, release.Version);
    }
    internal void DownloadFailed() => Set(Failure(ReleaseUpdateStatus.Failed));
    public void Dispose()
    {
        if (_disposed) return;
        Clear(); _channelCache.Clear(); _notifiedVersions.Clear(); _disposed = true;
        _authentication = null; _identity = ""; _client = null;
        _ownedClient?.Dispose(); _ownedClient = null;
        Set(new(ReleaseUpdateStatus.NotConfigured));
    }
}
