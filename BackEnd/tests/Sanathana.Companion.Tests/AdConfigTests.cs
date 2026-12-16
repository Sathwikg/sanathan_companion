using Microsoft.EntityFrameworkCore;
using Sanathana.Companion.Application.Common;
using Sanathana.Companion.Application.DTOs.Ads;
using Sanathana.Companion.Application.Services;
using Sanathana.Companion.Domain.Entities;
using Sanathana.Companion.Domain.Exceptions;
using Sanathana.Companion.Infrastructure.Seed;

namespace Sanathana.Companion.Tests;

/// <summary>
/// The ad configuration: the format master, the fixed places in the app an ad may go, and how
/// those places resolve for one seeker on one platform.
/// </summary>
public class AdConfigTests
{
    private static AdConfigService Service(TestHarness harness) => new(harness.UnitOfWork);

    private const string AndroidUnit = "ca-app-pub-1111111111111111/1111111111";
    private const string IosUnit = "ca-app-pub-2222222222222222/2222222222";

    private static SaveAdSlotDto Banner(string code, bool on = true, string? android = AndroidUnit, string? ios = IosUnit) => new()
    {
        Code = code,
        IsEnabled = on,
        AdFormatId = SeedConstants.AdFormatBannerId,
        AndroidAdUnitId = android,
        IosAdUnitId = ios
    };

    private static SaveAdConfigDto Config(bool adsEnabled = true, bool useTestAds = false, params SaveAdSlotDto[] slots) => new()
    {
        AdsEnabled = adsEnabled,
        UseTestAds = useTestAds,
        AndroidAppId = "ca-app-pub-1111111111111111~1111111111",
        IosAppId = "ca-app-pub-2222222222222222~2222222222",
        Slots = slots.ToList()
    };

    /// <summary>A seeker who has accepted the given notice version.</summary>
    private static async Task<Guid> SeekerAsync(TestHarness harness, int? noticeVersion = PrivacyNotice.CurrentVersion)
    {
        var userId = Guid.NewGuid();
        harness.Context.Users.Add(new User
        {
            UserId = userId,
            FullName = "Lakshmi Devi",
            Email = $"{userId:N}@example.org",
            MobileNumber = userId.ToString("N")[..10],
            PasswordHash = "x",
            RoleId = SeedConstants.SanathanRoleId,
            PrivacyNoticeVersion = noticeVersion
        });
        await harness.Context.SaveChangesAsync();
        return userId;
    }

    private static AdSlotDto Slot(IReadOnlyList<AdSlotDto> slots, string code) => slots.Single(s => s.Code == code);

    // ---------------------------------------------------------------- the master

    [Fact]
    public async Task The_six_formats_google_serves_are_seeded()
    {
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();

        Assert.Equal(
            new[] { "banner", "interstitial", "native", "rewarded", "rewardedInterstitial", "appOpen" },
            config.Formats.Select(f => f.Code));
    }

    [Fact]
    public async Task Every_format_carries_the_placement_rule_that_governs_it()
    {
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();

        Assert.All(config.Formats, f => Assert.False(string.IsNullOrWhiteSpace(f.PlacementGuidance)));
    }

    [Fact]
    public async Task The_full_screen_formats_are_marked_as_such()
    {
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();
        var fullScreen = config.Formats.Where(f => f.IsFullScreen).Select(f => f.Code).ToList();

        Assert.Equal(new[] { "interstitial", "rewarded", "rewardedInterstitial", "appOpen" }, fullScreen);
        Assert.Contains(config.Formats, f => f.Code == "rewarded" && f.RequiresUserOptIn);
    }

    [Fact]
    public async Task Ads_are_off_and_on_test_units_until_somebody_says_otherwise()
    {
        // Nobody should find out this feature exists because real ads appeared in front of seekers.
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();

        Assert.False(config.AdsEnabled);
        Assert.True(config.UseTestAds);
    }

    // ---------------------------------------------------------------- the places

    [Fact]
    public async Task Every_place_the_apps_have_is_seeded_so_the_screen_can_switch_it_off()
    {
        // The seed and the catalogue must agree: a place in the code with no row would show on the
        // screen as "off" while the apps had nothing stored for it, and a row with no place would
        // be a switch that changes nothing.
        using var harness = new TestHarness();

        var codes = await harness.Context.AdPlacements.Select(p => p.SlotCode).ToListAsync();

        Assert.Equal(AdSlots.All.Select(s => s.Code).OrderBy(c => c), codes.OrderBy(c => c));
    }

    [Fact]
    public async Task The_screen_lists_every_place_in_the_apps_order_with_the_formats_it_can_take()
    {
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();

        Assert.Equal(AdSlots.All.Select(s => s.Code), config.Slots.Select(s => s.Code));
        Assert.Equal(new[] { SeedConstants.AdFormatAppOpenId }, config.Slots.Single(s => s.Code == AdSlots.AppLaunch).AllowedFormatIds);
        Assert.Equal(new[] { SeedConstants.AdFormatBannerId }, config.Slots.Single(s => s.Code == AdSlots.HomeFeed).AllowedFormatIds);
    }

    [Fact]
    public async Task The_launch_ad_and_the_banners_start_switched_on_behind_the_master_switch()
    {
        // Each place is on so that turning on "Show ads" is the one step to start testing; the
        // master switch itself stays off until somebody turns it on.
        using var harness = new TestHarness();

        var config = await Service(harness).GetConfigAsync();

        Assert.All(config.Slots, s => Assert.True(s.IsEnabled));
        Assert.Equal(SeedConstants.AdFormatAppOpenId, config.Slots.Single(s => s.Code == AdSlots.AppLaunch).AdFormatId);
    }

    [Fact]
    public async Task A_place_that_is_not_in_the_app_is_refused()
    {
        using var harness = new TestHarness();

        await Assert.ThrowsAsync<BadRequestException>(() => Service(harness).SaveConfigAsync(
            Config(slots: Banner("favorites"))));
    }

    [Fact]
    public async Task A_place_that_is_switched_on_must_name_a_format()
    {
        using var harness = new TestHarness();

        var ex = await Assert.ThrowsAsync<BadRequestException>(() => Service(harness).SaveConfigAsync(
            Config(slots: new SaveAdSlotDto { Code = AdSlots.HomeFeed, IsEnabled = true, AdFormatId = null })));

        Assert.Contains("format", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_format_that_does_not_exist_is_refused()
    {
        using var harness = new TestHarness();

        await Assert.ThrowsAsync<BadRequestException>(() => Service(harness).SaveConfigAsync(
            Config(slots: new SaveAdSlotDto { Code = AdSlots.HomeFeed, IsEnabled = true, AdFormatId = Guid.NewGuid() })));
    }

    [Fact]
    public async Task A_place_cannot_be_given_a_format_it_cannot_render()
    {
        // A full-screen ad in the middle of the home page, or a banner at launch, would be a blank
        // space on the phone rather than an error here.
        using var harness = new TestHarness();
        var service = Service(harness);

        await Assert.ThrowsAsync<BadRequestException>(() => service.SaveConfigAsync(
            Config(slots: new SaveAdSlotDto { Code = AdSlots.HomeFeed, IsEnabled = true, AdFormatId = SeedConstants.AdFormatInterstitialId })));
        await Assert.ThrowsAsync<BadRequestException>(() => service.SaveConfigAsync(
            Config(slots: new SaveAdSlotDto { Code = AdSlots.AppLaunch, IsEnabled = true, AdFormatId = SeedConstants.AdFormatBannerId })));
    }

    [Fact]
    public async Task Switching_a_place_off_keeps_its_format_and_units_for_switching_back_on()
    {
        using var harness = new TestHarness();
        var service = Service(harness);

        await service.SaveConfigAsync(Config(slots: Banner(AdSlots.Calendar, on: false)));

        var row = await harness.Context.AdPlacements.SingleAsync(p => p.SlotCode == AdSlots.Calendar);
        Assert.False(row.IsEnabled);
        Assert.Equal(SeedConstants.AdFormatBannerId, row.AdFormatId);
        Assert.Equal(AndroidUnit, row.AndroidAdUnitId);
    }

    [Fact]
    public async Task Saving_twice_updates_the_one_row_for_a_place()
    {
        using var harness = new TestHarness();
        var service = Service(harness);

        await service.SaveConfigAsync(Config(slots: Banner(AdSlots.HomeFeed, android: "ca-app-pub-1/1")));
        await service.SaveConfigAsync(Config(slots: Banner(AdSlots.HomeFeed, android: "ca-app-pub-1/2")));

        var rows = await harness.Context.AdPlacements.Where(p => p.SlotCode == AdSlots.HomeFeed).ToListAsync();
        Assert.Single(rows);
        Assert.Equal("ca-app-pub-1/2", rows[0].AndroidAdUnitId);
    }

    [Fact]
    public async Task A_place_with_no_row_is_created_when_saved()
    {
        // The seed may be missing a row on an old database; saving the screen repairs it.
        using var harness = new TestHarness();
        harness.Context.AdPlacements.RemoveRange(harness.Context.AdPlacements);
        await harness.Context.SaveChangesAsync();

        await Service(harness).SaveConfigAsync(Config(slots: Banner(AdSlots.SadhanaList)));

        Assert.True((await harness.Context.AdPlacements.SingleAsync(p => p.SlotCode == AdSlots.SadhanaList)).IsEnabled);
    }

    // ---------------------------------------------------------------- what a phone is told

    private static async Task<AdConfigService> ConfiguredAsync(TestHarness harness, bool useTestAds)
    {
        var service = Service(harness);
        await service.SaveConfigAsync(Config(useTestAds: useTestAds, slots: Banner(AdSlots.HomeFeed)));
        return service;
    }

    [Fact]
    public async Task Every_place_gets_an_answer_even_when_it_is_no()
    {
        using var harness = new TestHarness();

        var slots = await Service(harness).GetSlotsAsync(null, "Android");

        Assert.Equal(AdSlots.All.Select(s => s.Code), slots.Select(s => s.Code));
        Assert.All(slots, s => Assert.False(s.ShowAd));
    }

    [Fact]
    public async Task A_configured_place_resolves_to_that_platform_s_unit()
    {
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: false);
        var seeker = await SeekerAsync(harness);

        var android = Slot(await service.GetSlotsAsync(seeker, "Android"), AdSlots.HomeFeed);
        var ios = Slot(await service.GetSlotsAsync(seeker, "iOS"), AdSlots.HomeFeed);

        Assert.True(android.ShowAd);
        Assert.Equal("banner", android.FormatCode);
        Assert.Equal(AndroidUnit, android.AdUnitId);
        Assert.Equal(IosUnit, ios.AdUnitId);
        Assert.False(android.IsTestAd);
    }

    [Fact]
    public async Task Test_mode_substitutes_googles_own_units_rather_than_the_real_ones()
    {
        // Clicking your own live ads is what gets an AdMob account suspended, so the safe path has
        // to be the one that happens by default while somebody is building a placement.
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: true);
        var seeker = await SeekerAsync(harness);

        var slots = await service.GetSlotsAsync(seeker, "Android");

        Assert.True(Slot(slots, AdSlots.HomeFeed).IsTestAd);
        Assert.Equal("ca-app-pub-3940256099942544/6300978111", Slot(slots, AdSlots.HomeFeed).AdUnitId);
        // Test mode serves even a place whose real unit nobody has entered yet: the seeded launch
        // ad has no unit, and is still testable.
        Assert.Equal("ca-app-pub-3940256099942544/9257395921", Slot(slots, AdSlots.AppLaunch).AdUnitId);
        Assert.Equal("appOpen", Slot(slots, AdSlots.AppLaunch).FormatCode);
    }

    [Fact]
    public async Task Real_mode_shows_nothing_in_a_place_that_has_no_real_unit()
    {
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: false);
        var seeker = await SeekerAsync(harness);

        Assert.False(Slot(await service.GetSlotsAsync(seeker, "Android"), AdSlots.AppLaunch).ShowAd);
    }

    [Fact]
    public async Task The_master_switch_beats_every_individual_place()
    {
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: false);
        var seeker = await SeekerAsync(harness);

        await service.SaveConfigAsync(Config(adsEnabled: false, slots: Banner(AdSlots.HomeFeed)));

        Assert.All(await service.GetSlotsAsync(seeker, "Android"), s => Assert.False(s.ShowAd));
    }

    [Fact]
    public async Task A_place_switched_off_shows_nothing()
    {
        using var harness = new TestHarness();
        var service = Service(harness);
        await service.SaveConfigAsync(Config(useTestAds: true, slots: new SaveAdSlotDto
        {
            Code = AdSlots.AppLaunch, IsEnabled = false, AdFormatId = SeedConstants.AdFormatAppOpenId
        }));
        var seeker = await SeekerAsync(harness);

        var slots = await service.GetSlotsAsync(seeker, "Android");

        Assert.False(Slot(slots, AdSlots.AppLaunch).ShowAd);
        Assert.True(Slot(slots, AdSlots.HomeFeed).ShowAd);
    }

    [Fact]
    public async Task The_web_gets_no_ad_because_this_feature_is_the_phone_apps()
    {
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: false);
        var seeker = await SeekerAsync(harness);

        Assert.All(await service.GetSlotsAsync(seeker, "Web"), s => Assert.False(s.ShowAd));
        Assert.All(await service.GetSlotsAsync(seeker, null), s => Assert.False(s.ShowAd));
    }

    [Fact]
    public async Task A_place_with_no_unit_for_this_platform_shows_nothing_rather_than_the_other_ones()
    {
        // Handing Android an iOS ad unit is an invalid request to the SDK, not a graceful fallback.
        using var harness = new TestHarness();
        var service = Service(harness);
        await service.SaveConfigAsync(Config(slots: Banner(AdSlots.HomeFeed, android: null)));
        var seeker = await SeekerAsync(harness);

        Assert.False(Slot(await service.GetSlotsAsync(seeker, "Android"), AdSlots.HomeFeed).ShowAd);
        Assert.True(Slot(await service.GetSlotsAsync(seeker, "iOS"), AdSlots.HomeFeed).ShowAd);
    }

    // ---------------------------------------------------------------- the notice

    [Fact]
    public async Task A_caller_with_no_account_sees_no_ads()
    {
        // A guest has accepted no notice, so nothing told them there would be ads.
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: true);

        Assert.All(await service.GetSlotsAsync(null, "Android"), s => Assert.False(s.ShowAd));
        Assert.All(await service.GetSlotsAsync(Guid.NewGuid(), "Android"), s => Assert.False(s.ShowAd));
    }

    [Fact]
    public async Task A_seeker_who_accepted_only_the_notice_that_said_no_ads_sees_none()
    {
        // Version 2 told seekers the app shows no ads. They see none until they accept the notice
        // that says otherwise; the consent gate asks them for it.
        using var harness = new TestHarness();
        var service = await ConfiguredAsync(harness, useTestAds: true);
        var onV2 = await SeekerAsync(harness, PrivacyNotice.AdsIntroducedVersion - 1);
        var never = await SeekerAsync(harness, null);
        var onV3 = await SeekerAsync(harness, PrivacyNotice.AdsIntroducedVersion);

        Assert.All(await service.GetSlotsAsync(onV2, "Android"), s => Assert.False(s.ShowAd));
        Assert.All(await service.GetSlotsAsync(never, "Android"), s => Assert.False(s.ShowAd));
        Assert.True(Slot(await service.GetSlotsAsync(onV3, "Android"), AdSlots.HomeFeed).ShowAd);
    }

    [Fact]
    public void The_notice_that_introduced_ads_is_one_the_server_still_publishes()
    {
        Assert.InRange(PrivacyNotice.AdsIntroducedVersion, PrivacyNotice.OldestAcceptedVersion, PrivacyNotice.CurrentVersion);
    }
}
