using App.Core.Auth;
using App.Core.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace App.Core.Services;

/// <summary>
/// The server's answer to "which places show an ad, and which ad unit", fetched once and shared by
/// every place in the app, so opening a screen never waits on the network for its ad.
/// </summary>
/// <remarks>
/// <para>
/// Asks nothing where there is no ads SDK (the browser, the iPhone for now) and nothing for a guest:
/// a guest has accepted no Privacy Notice, so nothing told them there would be ads, and the
/// endpoint is members-only anyway. Every other rule (the master switch, each place's switch, the
/// notice version, test units) is the server's, so the Ad Config screen governs the phones without
/// a release.
/// </para>
/// <para>
/// Kept for <see cref="FreshFor"/>, so a place switched off on the Ad Config screen stops showing
/// on phones within that time. Accepting the notice that introduced ads asks again at once.
/// A failed fetch shows no ads and tries again after <see cref="RetryAfter"/>.
/// </para>
/// </remarks>
public sealed class AdState : IUserSessionState, IDisposable
{
    public static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(2);

    private static readonly IReadOnlyDictionary<string, AdSlotModel> None =
        new Dictionary<string, AdSlotModel>(StringComparer.Ordinal);

    private readonly IApiClient _api;
    private readonly IAdService _ads;
    private readonly AuthenticationStateProvider _auth;
    private readonly PrivacyState _privacy;
    private readonly TimeProvider _clock;

    private IReadOnlyDictionary<string, AdSlotModel> _slots = None;
    private DateTimeOffset? _fetchedAt;
    private DateTimeOffset _retryAt = DateTimeOffset.MinValue;
    private Task<IReadOnlyDictionary<string, AdSlotModel>>? _loading;
    private bool _noticeWasOwed;

    /// <summary>Bumped on every <see cref="Reset"/> so an answer fetched for a previous user is dropped.</summary>
    private int _generation;

    public AdState(IApiClient api, IAdService ads, AuthenticationStateProvider auth, PrivacyState privacy, TimeProvider? clock = null)
    {
        _api = api;
        _ads = ads;
        _auth = auth;
        _privacy = privacy;
        _clock = clock ?? TimeProvider.System;
        _privacy.Changed += OnPrivacyChanged;
    }

    /// <summary>
    /// The ad to show in <paramref name="code"/>, or null for none. Null whenever anything is
    /// uncertain: no SDK, a guest, offline, the server said no, or it named no ad unit.
    /// </summary>
    public async Task<AdSlotModel?> GetAsync(string code)
    {
        if (!_ads.IsSupported) return null;

        var slots = await LoadAsync();
        return slots.TryGetValue(code, out var slot) && slot.ShowAd && !string.IsNullOrWhiteSpace(slot.AdUnitId)
            ? slot
            : null;
    }

    private Task<IReadOnlyDictionary<string, AdSlotModel>> LoadAsync()
    {
        var now = _clock.GetUtcNow();
        if (_fetchedAt is { } at && now - at < FreshFor) return Task.FromResult(_slots);
        if (_loading is { IsCompleted: false }) return _loading;    // one request, however many places ask
        if (now < _retryAt) return Task.FromResult(_slots);

        return _loading = FetchAsync(_generation);
    }

    private async Task<IReadOnlyDictionary<string, AdSlotModel>> FetchAsync(int generation)
    {
        try
        {
            var state = await _auth.GetAuthenticationStateAsync();
            if (!GuestSession.IsMember(state.User)) return None;

            var list = await _api.GetAdSlotsAsync(ClientPlatform.Name);
            if (generation != _generation) return None;

            _slots = list
                .Where(s => !string.IsNullOrEmpty(s.Code))
                .GroupBy(s => s.Code, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            _fetchedAt = _clock.GetUtcNow();
            return _slots;
        }
        catch
        {
            // Offline, or a server without the endpoint yet: no ads, and ask again a little later.
            if (generation == _generation) _retryAt = _clock.GetUtcNow() + RetryAfter;
            return generation == _generation ? _slots : None;
        }
    }

    /// <summary>
    /// The seeker has just accepted the notice that says there are ads: the answer fetched while it
    /// was owed was "none", and must not stand for the next quarter of an hour.
    /// </summary>
    private void OnPrivacyChanged()
    {
        var owed = _privacy.NoticeUpdateRequired;
        if (_noticeWasOwed && !owed) Invalidate();
        _noticeWasOwed = owed;
    }

    private void Invalidate()
    {
        _generation++;
        _loading = null;
        _fetchedAt = null;
        _retryAt = DateTimeOffset.MinValue;
    }

    /// <summary>Another user signed in or out: the next one's answer is fetched afresh.</summary>
    public void Reset()
    {
        Invalidate();
        _slots = None;
        _noticeWasOwed = false;
    }

    public void Dispose() => _privacy.Changed -= OnPrivacyChanged;
}
