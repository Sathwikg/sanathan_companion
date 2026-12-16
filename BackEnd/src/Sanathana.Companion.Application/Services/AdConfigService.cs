using Sanathana.Companion.Application.Common;
using Sanathana.Companion.Application.DTOs.Ads;
using Sanathana.Companion.Application.Interfaces;
using Sanathana.Companion.Domain.Entities;
using Sanathana.Companion.Domain.Exceptions;
using Sanathana.Companion.Domain.Interfaces;

namespace Sanathana.Companion.Application.Services;

public class AdConfigService : IAdConfigService
{
    private readonly IUnitOfWork _uow;

    public AdConfigService(IUnitOfWork uow) => _uow = uow;

    /// <summary>
    /// Google's public test ad units, which serve a placeholder ad to anybody.
    /// </summary>
    /// <remarks>
    /// Substituted whenever test mode is on, so a half-configured placement shows a test ad rather
    /// than a real one. Clicking your own live ads is what gets an AdMob account suspended, and the
    /// easiest way for that to happen is somebody testing against production ad units.
    /// These ids are published by Google and are the same for everyone.
    /// </remarks>
    private static readonly IReadOnlyDictionary<string, string> AndroidTestUnits = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["banner"] = "ca-app-pub-3940256099942544/6300978111",
        ["interstitial"] = "ca-app-pub-3940256099942544/1033173712",
        ["native"] = "ca-app-pub-3940256099942544/2247696110",
        ["rewarded"] = "ca-app-pub-3940256099942544/5224354917",
        ["rewardedInterstitial"] = "ca-app-pub-3940256099942544/5354046379",
        ["appOpen"] = "ca-app-pub-3940256099942544/9257395921"
    };

    private static readonly IReadOnlyDictionary<string, string> IosTestUnits = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["banner"] = "ca-app-pub-3940256099942544/2934735716",
        ["interstitial"] = "ca-app-pub-3940256099942544/4411468910",
        ["native"] = "ca-app-pub-3940256099942544/3986624511",
        ["rewarded"] = "ca-app-pub-3940256099942544/1712485313",
        ["rewardedInterstitial"] = "ca-app-pub-3940256099942544/6978759866",
        ["appOpen"] = "ca-app-pub-3940256099942544/5575463023"
    };

    public async Task<AdConfigDto> GetConfigAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _uow.Ads.GetSettingsAsync(cancellationToken);
        var formats = await _uow.Ads.GetFormatsAsync(cancellationToken);
        var placements = (await _uow.Ads.GetPlacementsAsync(cancellationToken)).ToDictionary(p => p.SlotCode, StringComparer.Ordinal);
        var formatIdByCode = formats.ToDictionary(f => f.Code, f => f.Id, StringComparer.Ordinal);

        var dto = new AdConfigDto
        {
            AdsEnabled = settings.AdsEnabled,
            AndroidAppId = settings.AndroidAppId,
            IosAppId = settings.IosAppId,
            UseTestAds = settings.UseTestAds,
            Formats = formats.Select(ToDto).ToList()
        };

        // Every place the apps have, in the apps' order, whether or not a row exists for it yet. A
        // row that names a place the apps no longer have is left out: nothing could show it.
        foreach (var slot in AdSlots.All)
        {
            placements.TryGetValue(slot.Code, out var placement);

            dto.Slots.Add(new AdSlotConfigDto
            {
                Code = slot.Code,
                AllowedFormatIds = slot.FormatCodes.Where(formatIdByCode.ContainsKey).Select(c => formatIdByCode[c]).ToList(),
                IsEnabled = placement?.IsEnabled ?? false,
                AdFormatId = placement?.AdFormatId,
                AndroidAdUnitId = placement?.AndroidAdUnitId,
                IosAdUnitId = placement?.IosAdUnitId
            });
        }

        return dto;
    }

    public async Task SaveConfigAsync(SaveAdConfigDto dto, CancellationToken cancellationToken = default)
    {
        var settings = await _uow.Ads.GetSettingsAsync(cancellationToken);
        settings.AdsEnabled = dto.AdsEnabled;
        settings.AndroidAppId = Trim(dto.AndroidAppId);
        settings.IosAppId = Trim(dto.IosAppId);
        settings.UseTestAds = dto.UseTestAds;

        var formats = (await _uow.Ads.GetFormatsAsync(cancellationToken)).ToDictionary(f => f.Id);
        var existing = (await _uow.Ads.GetPlacementsAsync(cancellationToken)).ToDictionary(p => p.SlotCode, StringComparer.Ordinal);

        foreach (var item in dto.Slots)
        {
            var slot = AdSlots.Find(item.Code)
                ?? throw new BadRequestException($"'{item.Code}' is not a place in the app that can show an ad.");

            // An enabled place has to name a format, one that exists, is still offered, and that
            // this place can render. Without this a place could be switched on pointing at nothing
            // (or at a full-screen format in a banner's spot), and the failure would surface as a
            // blank space on a phone rather than as an error here.
            if (item.IsEnabled)
            {
                if (item.AdFormatId is not { } formatId || !formats.TryGetValue(formatId, out var format))
                    throw new BadRequestException("Choose an ad format for every place you switch on.");

                if (!format.IsActive)
                    throw new BadRequestException($"The '{format.Name}' format is not available.");

                if (!slot.FormatCodes.Contains(format.Code, StringComparer.Ordinal))
                    throw new BadRequestException($"This place cannot show the '{format.Name}' format.");
            }

            existing.TryGetValue(slot.Code, out var placement);

            if (placement is null)
            {
                placement = new AdPlacement { Id = Guid.NewGuid(), SlotCode = slot.Code };
                await _uow.Ads.AddPlacementAsync(placement, cancellationToken);
                existing[slot.Code] = placement;
            }

            placement.IsEnabled = item.IsEnabled;
            // The format is kept when a place is switched off: a place offers only formats it can
            // render, so switching it back on can only ever bring back a valid choice.
            if (item.AdFormatId is { } chosen && formats.TryGetValue(chosen, out var chosenFormat)
                && slot.FormatCodes.Contains(chosenFormat.Code, StringComparer.Ordinal))
                placement.AdFormatId = chosen;
            placement.AndroidAdUnitId = Trim(item.AndroidAdUnitId);
            placement.IosAdUnitId = Trim(item.IosAdUnitId);
        }

        await _uow.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AdSlotDto>> GetSlotsAsync(Guid? userId, string? platform, CancellationToken cancellationToken = default)
    {
        var none = AdSlots.All.Select(s => new AdSlotDto { Code = s.Code, ShowAd = false }).ToList();

        var settings = await _uow.Ads.GetSettingsAsync(cancellationToken);
        if (!settings.AdsEnabled) return none;

        var isAndroid = string.Equals(platform, "Android", StringComparison.OrdinalIgnoreCase);
        var isIos = string.Equals(platform, "iOS", StringComparison.OrdinalIgnoreCase);

        // The web build shows no ads: this whole feature is the phone apps, and answering for an
        // unknown platform would mean guessing which ad unit to hand out.
        if (!isAndroid && !isIos) return none;

        // Only a seeker who has accepted a notice that says there are ads (DPDP Act, sections 5
        // and 6). Version 2 says the app shows none, so its seekers see none until they accept 3.
        // A caller with no account has accepted nothing.
        if (userId is not { } id) return none;
        var user = await _uow.Users.GetByIdAsync(id, cancellationToken);
        if (user is null || (user.PrivacyNoticeVersion ?? 0) < PrivacyNotice.AdsIntroducedVersion) return none;

        // TODO(Premium): the notice promises that a Premium subscriber is asked for no ads at all.
        // There is no Premium yet; when there is, return `none` here for an active subscriber.

        var placements = (await _uow.Ads.GetPlacementsAsync(cancellationToken)).ToDictionary(p => p.SlotCode, StringComparer.Ordinal);

        return AdSlots.All.Select(slot =>
        {
            var answer = new AdSlotDto { Code = slot.Code, ShowAd = false };

            if (!placements.TryGetValue(slot.Code, out var placement) || !placement.IsEnabled) return answer;
            if (placement.AdFormat is not { IsActive: true } format) return answer;
            if (!slot.FormatCodes.Contains(format.Code, StringComparer.Ordinal)) return answer;

            var unit = isAndroid ? placement.AndroidAdUnitId : placement.IosAdUnitId;

            if (settings.UseTestAds)
            {
                var testUnits = isAndroid ? AndroidTestUnits : IosTestUnits;
                testUnits.TryGetValue(format.Code, out unit);
            }

            // A place with no unit for this platform shows nothing rather than falling back to the
            // other platform's unit, which would be an invalid request to the SDK.
            if (string.IsNullOrWhiteSpace(unit)) return answer;

            answer.ShowAd = true;
            answer.FormatCode = format.Code;
            answer.AdUnitId = unit;
            answer.IsTestAd = settings.UseTestAds;
            return answer;
        }).ToList();
    }

    private static AdFormatDto ToDto(AdFormat f) => new()
    {
        Id = f.Id,
        Code = f.Code,
        Name = f.Name,
        Description = f.Description,
        PlacementGuidance = f.PlacementGuidance,
        IsFullScreen = f.IsFullScreen,
        RequiresUserOptIn = f.RequiresUserOptIn,
        DisplayOrder = f.DisplayOrder,
        IsActive = f.IsActive
    };

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
