using System.Diagnostics;

namespace App.Core.Services;

/// <summary>
/// When this run of the app started, and whether its one launch ad has been used.
/// </summary>
/// <remarks>
/// Static rather than scoped: the launch ad belongs to the process, not to the Blazor scope, which
/// Android can rebuild (a theme change re-creates the activity) without the app being launched
/// again. The native host calls <see cref="MarkStarted"/> first thing, so the clock reads from the
/// real start and not from whenever the first page happened to ask.
/// </remarks>
public static class AppLaunchClock
{
    private static readonly long StartedAt;
    private static int _launchAdClaimed;

    // An explicit static constructor, so the clock starts exactly when the type is first touched
    // (by MarkStarted) and not at some earlier or later moment of the runtime's choosing.
    static AppLaunchClock() => StartedAt = Stopwatch.GetTimestamp();

    /// <summary>Starts the clock; later calls change nothing.</summary>
    public static void MarkStarted() => _ = StartedAt;

    public static TimeSpan SinceStart => Stopwatch.GetElapsedTime(StartedAt);

    /// <summary>True exactly once per process: the caller may show the launch ad.</summary>
    public static bool TryClaimLaunchAd() => Interlocked.Exchange(ref _launchAdClaimed, 1) == 0;
}
