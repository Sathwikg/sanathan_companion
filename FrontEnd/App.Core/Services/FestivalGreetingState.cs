using App.Core.Models;

namespace App.Core.Services;

/// <summary>
/// Whether this device still owes the seeker today's festival greeting, and whether it is on screen.
/// The greeting appears once a day per device: the phone app and the website each keep their own
/// record (<see cref="IDevicePreferences"/>), so opening one never uses up the other's.
/// </summary>
/// <remarks>
/// Scoped rather than held by the component because a language switch re-creates the layout and
/// everything in it: an open greeting must survive that instead of vanishing half seen.
/// "Today" is the server's day (India Standard Time), the one the festival dates are written in.
/// </remarks>
public sealed class FestivalGreetingState : IUserSessionState
{
    /// <summary>How long a failed check waits before the next page visit may try again.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(5);

    private static readonly IReadOnlyList<CalendarFestival> None = Array.Empty<CalendarFestival>();

    private readonly IApiClient _api;
    private readonly IDevicePreferences _device;
    private readonly RegionState _region;
    private readonly TimeProvider _clock;

    private Task<IReadOnlyList<CalendarFestival>>? _loading;
    private IReadOnlyList<CalendarFestival> _due = None;

    /// <summary>
    /// The day and region <see cref="_due"/> answers for, "no festival" included. Festivals are kept
    /// region by region, and a guest starts on the first region in the list: choosing their own must
    /// ask again instead of keeping the other region's "nothing today".
    /// </summary>
    private (DateOnly Day, Guid? Region)? _dueFor;
    private DateOnly? _settledDay;
    private DateTimeOffset _retryAt = DateTimeOffset.MinValue;

    /// <summary>Bumped on every <see cref="Reset"/> so a check started for a previous user is dropped.</summary>
    private int _generation;

    public FestivalGreetingState(IApiClient api, IDevicePreferences device, RegionState region, TimeProvider? clock = null)
    {
        _api = api;
        _device = device;
        _region = region;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>The festivals being greeted while <see cref="IsOpen"/>.</summary>
    public IReadOnlyList<CalendarFestival> Festivals { get; private set; } = None;

    public bool IsOpen { get; private set; }

    public event Action? Changed;

    private DateOnly Today => DateOnly.FromDateTime(AppClock.ToIst(_clock.GetUtcNow().UtcDateTime));

    /// <summary>
    /// Today's festivals when the greeting has not been shown on this device yet; empty otherwise.
    /// Cheap to call on every page visit: an answered day costs a date comparison.
    /// </summary>
    public Task<IReadOnlyList<CalendarFestival>> GetDueAsync()
    {
        var today = Today;
        if (_settledDay == today) return Task.FromResult(None);
        if (_dueFor == (today, _region.SelectedRegionId)) return Task.FromResult(_due);
        if (_loading is { IsCompleted: false }) return _loading;   // one request, however many ask
        if (_clock.GetUtcNow() < _retryAt) return Task.FromResult(None);

        return _loading = LoadAsync(today, _generation);
    }

    private async Task<IReadOnlyList<CalendarFestival>> LoadAsync(DateOnly today, int generation)
    {
        try
        {
            if (await ReadShownAsync() == Stamp(today))
            {
                if (generation == _generation) _settledDay = today;
                return None;
            }

            await _region.EnsureLoadedAsync();
            var region = _region.SelectedRegionId;
            var festivals = await _api.GetTodayFestivalsAsync(region);
            if (generation != _generation) return None;

            _due = festivals;
            _dueFor = (today, region);
            return _due;
        }
        catch
        {
            // Offline, or a server without the endpoint yet. Nothing is recorded, so the greeting
            // still appears later today once it can be had.
            if (generation == _generation) _retryAt = _clock.GetUtcNow() + RetryAfter;
            return None;
        }
    }

    /// <summary>Puts the greeting on screen and records that this device has shown today's.</summary>
    public async Task ShowAsync(IReadOnlyList<CalendarFestival> festivals)
    {
        if (festivals.Count == 0 || IsOpen) return;

        var today = Today;
        Festivals = festivals;
        IsOpen = true;
        Settle();
        Changed?.Invoke();

        try { await _device.SetTextAsync(DevicePreferenceKeys.FestivalGreetingShownOn, Stamp(today)); }
        catch { /* storage refused (private browsing): it may greet again on the next start */ }
    }

    /// <summary>Asks no more today in this run of the app, without recording the greeting as seen.</summary>
    public void Settle()
    {
        _settledDay = Today;
        _due = None;
        _dueFor = null;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Festivals = None;
        Changed?.Invoke();
    }

    /// <summary>Another user signed in or out: close, and read this device's record afresh.</summary>
    public void Reset()
    {
        _generation++;
        _loading = null;
        _due = None;
        _dueFor = null;
        _settledDay = null;
        _retryAt = DateTimeOffset.MinValue;
        Close();
    }

    private async Task<string?> ReadShownAsync()
    {
        try { return await _device.GetTextAsync(DevicePreferenceKeys.FestivalGreetingShownOn); }
        catch { return null; }
    }

    private static string Stamp(DateOnly day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
