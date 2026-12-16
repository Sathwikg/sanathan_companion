using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using App.Core.Auth;
using App.Core.Models;
using App.Core.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace App.Tests;

/// <summary>
/// Which places show an ad is the server's answer, asked once and shared; a phone without an ads
/// SDK, and a guest, never ask at all.
/// </summary>
public class AdStateTests
{
    public class FakeApi : DispatchProxy
    {
        public Func<Task<List<AdSlotModel>>> Slots { get; set; } = () => Task.FromResult(new List<AdSlotModel>());
        public int SlotCalls { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method?.Name)
            {
                case nameof(IApiClient.GetAdSlotsAsync): SlotCalls++; return Slots();
                default: throw new HttpRequestException("offline");
            }
        }
    }

    private sealed class Sdk : IAdService
    {
        public bool IsSupported { get; init; } = true;
        public Task<bool> ShowAppOpenAsync(string adUnitId, TimeSpan loadTimeout, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> ShowBannerAsync(string slotId, string adUnitId, AdBannerSize size, AdBannerFrame frame) => Task.FromResult(false);
        public void MoveBanner(string slotId, AdBannerFrame frame) { }
        public void RemoveBanner(string slotId) { }
    }

    private sealed class Auth : AuthenticationStateProvider
    {
        public ClaimsPrincipal User { get; set; } = new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "Lakshmi") }, "jwt"));
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(User));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static readonly AdSlotModel HomeBanner = new()
    {
        Code = AdSlotCodes.HomeFeed, ShowAd = true, FormatCode = "banner", AdUnitId = "ca-app-pub-3940256099942544/6300978111", IsTestAd = true
    };

    private sealed record Rig(AdState State, FakeApi Api, Auth Auth, PrivacyState Privacy, Clock Clock);

    private static Rig Start(bool sdk = true)
    {
        var api = DispatchProxy.Create<IApiClient, FakeApi>();
        var fake = (FakeApi)(object)api;
        fake.Slots = () => Task.FromResult(new List<AdSlotModel> { HomeBanner, new() { Code = AdSlotCodes.Calendar, ShowAd = false } });
        var auth = new Auth();
        var privacy = new PrivacyState(api);
        var clock = new Clock();
        return new Rig(new AdState(api, new Sdk { IsSupported = sdk }, auth, privacy, clock), fake, auth, privacy, clock);
    }

    [Fact]
    public async Task A_place_the_server_turned_on_gets_its_ad_and_one_it_did_not_gets_none()
    {
        var rig = Start();

        Assert.Equal(HomeBanner.AdUnitId, (await rig.State.GetAsync(AdSlotCodes.HomeFeed))?.AdUnitId);
        Assert.Null(await rig.State.GetAsync(AdSlotCodes.Calendar));
        Assert.Null(await rig.State.GetAsync(AdSlotCodes.AppLaunch));
    }

    [Fact]
    public async Task Every_place_on_a_screen_shares_one_request()
    {
        var rig = Start();

        await Task.WhenAll(
            rig.State.GetAsync(AdSlotCodes.HomeFeed),
            rig.State.GetAsync(AdSlotCodes.AppLaunch),
            rig.State.GetAsync(AdSlotCodes.Calendar));
        await rig.State.GetAsync(AdSlotCodes.SadhanaList);

        Assert.Equal(1, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task The_answer_is_asked_again_after_a_quarter_of_an_hour()
    {
        // So a place switched off on the Ad Config screen stops showing without a new release.
        var rig = Start();
        await rig.State.GetAsync(AdSlotCodes.HomeFeed);

        rig.Clock.Now += AdState.FreshFor - TimeSpan.FromSeconds(1);
        await rig.State.GetAsync(AdSlotCodes.HomeFeed);
        Assert.Equal(1, rig.Api.SlotCalls);

        rig.Clock.Now += TimeSpan.FromSeconds(2);
        await rig.State.GetAsync(AdSlotCodes.HomeFeed);
        Assert.Equal(2, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task Where_there_is_no_ads_sdk_nothing_is_asked()
    {
        // The website and the iPhone: no request, no ad, no gap on the page.
        var rig = Start(sdk: false);

        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Equal(0, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task A_guest_is_never_asked_for()
    {
        // A guest accepted no notice; the endpoint is members-only too, and a 401 would sign nobody out
        // only because this never sends it.
        var rig = Start();
        rig.Auth.User = GuestSession.CreatePrincipal();

        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Equal(0, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task Offline_shows_no_ads_and_waits_before_trying_again()
    {
        var rig = Start();
        rig.Api.Slots = () => throw new HttpRequestException("offline");

        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Equal(1, rig.Api.SlotCalls);

        rig.Api.Slots = () => Task.FromResult(new List<AdSlotModel> { HomeBanner });
        rig.Clock.Now += AdState.RetryAfter;
        Assert.NotNull(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
    }

    [Fact]
    public async Task Accepting_the_notice_that_announced_ads_asks_again_at_once()
    {
        // The answer fetched while the notice was owed was "no ads", and must not stand for 15 minutes.
        var rig = Start();
        rig.Privacy.Set(new PrivacySettings { NoticeUpdateRequired = true });
        rig.Api.Slots = () => Task.FromResult(new List<AdSlotModel>());
        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));

        rig.Api.Slots = () => Task.FromResult(new List<AdSlotModel> { HomeBanner });
        rig.Privacy.Set(new PrivacySettings { NoticeUpdateRequired = false });

        Assert.NotNull(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Equal(2, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task The_next_account_never_inherits_the_previous_ones_answer()
    {
        var rig = Start();
        await rig.State.GetAsync(AdSlotCodes.HomeFeed);

        rig.State.Reset();
        rig.Api.Slots = () => Task.FromResult(new List<AdSlotModel>());

        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
        Assert.Equal(2, rig.Api.SlotCalls);
    }

    [Fact]
    public async Task A_place_with_no_ad_unit_shows_nothing()
    {
        var rig = Start();
        rig.Api.Slots = () => Task.FromResult(new List<AdSlotModel> { new() { Code = AdSlotCodes.HomeFeed, ShowAd = true, FormatCode = "banner" } });

        Assert.Null(await rig.State.GetAsync(AdSlotCodes.HomeFeed));
    }

    [Fact]
    public void The_launch_ad_is_claimed_once_per_run_of_the_app()
    {
        // Static, so this test cannot assume it is the first to claim: it only checks that two
        // claims in a row never both succeed.
        var first = AppLaunchClock.TryClaimLaunchAd();
        var second = AppLaunchClock.TryClaimLaunchAd();

        Assert.False(first && second);
        Assert.False(second);
    }

    [Fact]
    public void The_apps_places_are_the_servers_places()
    {
        // The server seeds one row per place so the Ad Config screen can switch it off; a place only
        // the app knew would show ads nobody could turn off, and one only the server knew would be a
        // switch that changed nothing.
        var root = FindRepoRoot();
        var server = File.ReadAllText(Path.Combine(root.FullName,
            "BackEnd", "src", "Sanathana.Companion.Application", "Common", "AdSlots.cs"));

        var serverCodes = Regex.Matches(server, @"public const string \w+ = ""(\w+)"";")
            .Select(m => m.Groups[1].Value)
            .ToList();

        Assert.Equal(AdSlotCodes.All.OrderBy(c => c), serverCodes.OrderBy(c => c));
    }

    [Fact]
    public void Every_place_is_on_a_screen_or_in_the_layout()
    {
        // A place in the catalogue that nothing renders is a switch on the Ad Config screen that
        // does nothing.
        var root = FindRepoRoot();
        var ui = Path.Combine(root.FullName, "FrontEnd", "App.UI.Shared");
        var markup = string.Join('\n', Directory.EnumerateFiles(ui, "*.razor", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Select(File.ReadAllText));

        Assert.Contains("<AppLaunchAd />", markup);
        foreach (var name in new[] { "HomeFeed", "SadhanaComplete", "SadhanaList", "Calendar" })
            Assert.Contains($"<AdSlot Code=\"@AdSlotCodes.{name}\"", markup);
    }

    private static DirectoryInfo FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "BackEnd")) && Directory.Exists(Path.Combine(dir.FullName, "FrontEnd")))
                return dir;
        }
        throw new DirectoryNotFoundException("The repository root (BackEnd + FrontEnd) was not found above the test binaries.");
    }
}
