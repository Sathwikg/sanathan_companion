using System.Reflection;
using App.Core.Auth;
using App.Core.Config;
using App.Core.Models;
using App.Core.Services;

namespace App.Tests;

/// <summary>
/// The festival greeting appears once a day on each device, and a day on which it could not be
/// shown is never recorded as one on which it was.
/// </summary>
public class FestivalGreetingTests
{
    public class FakeApi : DispatchProxy
    {
        public Func<Task<List<CalendarFestival>>> Festivals { get; set; } = () => Task.FromResult(new List<CalendarFestival>());
        public Func<Task<MediaFile?>> Media { get; set; } = () => Task.FromResult<MediaFile?>(null);
        public int FestivalCalls { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method?.Name)
            {
                case nameof(IApiClient.GetTodayFestivalsAsync): FestivalCalls++; return Festivals();
                case nameof(IApiClient.GetRegionOptionsAsync): return Task.FromResult(new List<RegionOption>());
                case nameof(IApiClient.GetMediaTicketAsync):
                    return Task.FromResult<MediaTicket?>(new MediaTicket { Ticket = "T", ExpiresAtUtc = DateTime.UtcNow.AddHours(6) });
                case nameof(IApiClient.GetMediaFileAsync): return Media();
                default: throw new HttpRequestException("offline");
            }
        }
    }

    private sealed class Device : IDevicePreferences
    {
        private readonly Dictionary<string, string> _values = new();
        public Task<bool> GetFlagAsync(string key, bool fallback = false) => Task.FromResult(fallback);
        public Task SetFlagAsync(string key, bool value) => Task.CompletedTask;
        public Task<string?> GetTextAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task SetTextAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
    }

    private sealed class NoTokens : ITokenStore
    {
        public Task<string?> GetTokenAsync() => Task.FromResult<string?>(null);
        public Task<string?> GetRefreshTokenAsync() => Task.FromResult<string?>(null);
        public Task SetTokensAsync(string accessToken, string refreshToken) => Task.CompletedTask;
        public Task ClearTokenAsync() => Task.CompletedTask;
    }

    private sealed class Clock : TimeProvider
    {
        // 15 December 2026, 06:30 in India.
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static (IApiClient Api, FakeApi Fake) Api()
    {
        var api = DispatchProxy.Create<IApiClient, FakeApi>();
        return (api, (FakeApi)(object)api);
    }

    /// <summary>A fresh start of the app on the given device.</summary>
    private static FestivalGreetingState Start(IApiClient api, IDevicePreferences device, TimeProvider clock)
        => new(api, device, new RegionState(api, new NoTokens()), clock);

    private static Func<Task<List<CalendarFestival>>> Diwali
        => () => Task.FromResult(new List<CalendarFestival> { new() { Id = Guid.NewGuid(), Name = "Diwali" } });

    [Fact]
    public async Task It_greets_once_a_day_and_again_the_next_day()
    {
        var (api, fake) = Api();
        fake.Festivals = Diwali;
        var device = new Device();
        var clock = new Clock();

        var first = Start(api, device, clock);
        var due = await first.GetDueAsync();
        Assert.Equal("Diwali", Assert.Single(due).Name);
        await first.ShowAsync(due);
        Assert.True(first.IsOpen);
        first.Close();
        Assert.Empty(await first.GetDueAsync());

        // The app is closed and opened again the same day.
        Assert.Empty(await Start(api, device, clock).GetDueAsync());
        Assert.Equal(1, fake.FestivalCalls);

        // Midnight in India is 18:30 UTC: the app left open is due again without a restart.
        clock.Now = new DateTimeOffset(2026, 12, 15, 18, 31, 0, TimeSpan.Zero);
        Assert.Single(await first.GetDueAsync());
    }

    [Fact]
    public async Task The_phone_and_the_website_each_greet()
    {
        var (api, fake) = Api();
        fake.Festivals = Diwali;
        var clock = new Clock();

        var phone = Start(api, new Device(), clock);
        await phone.ShowAsync(await phone.GetDueAsync());

        Assert.Single(await Start(api, new Device(), clock).GetDueAsync());
    }

    [Fact]
    public async Task A_greeting_that_was_fetched_but_not_shown_is_still_due()
    {
        var (api, fake) = Api();
        fake.Festivals = Diwali;
        var state = Start(api, new Device(), new Clock());

        Assert.Single(await state.GetDueAsync());      // on the japa screen, say: not shown
        Assert.Single(await state.GetDueAsync());
        Assert.Equal(1, fake.FestivalCalls);
    }

    [Fact]
    public async Task An_ordinary_day_is_asked_about_once()
    {
        var (api, fake) = Api();
        var state = Start(api, new Device(), new Clock());

        Assert.Empty(await state.GetDueAsync());
        Assert.Empty(await state.GetDueAsync());
        Assert.Equal(1, fake.FestivalCalls);
    }

    [Fact]
    public async Task Choosing_a_region_that_keeps_the_festival_greets_after_one_that_does_not()
    {
        var (api, fake) = Api();
        var region = new RegionState(api, new NoTokens());
        var state = new FestivalGreetingState(api, new Device(), region, new Clock());
        Assert.Empty(await state.GetDueAsync());          // the region a guest starts on

        fake.Festivals = Diwali;
        region.Select(Guid.NewGuid());
        var due = await state.GetDueAsync();
        Assert.Single(due);

        await state.ShowAsync(due);
        state.Close();
        region.Select(Guid.NewGuid());
        Assert.Empty(await state.GetDueAsync());          // once a day, whatever the region
    }

    [Fact]
    public async Task An_unreachable_server_is_asked_again_later_not_on_every_page()
    {
        var (api, fake) = Api();
        fake.Festivals = () => Task.FromException<List<CalendarFestival>>(new HttpRequestException("offline"));
        var clock = new Clock();
        var state = Start(api, new Device(), clock);

        Assert.Empty(await state.GetDueAsync());
        Assert.Empty(await state.GetDueAsync());
        Assert.Equal(1, fake.FestivalCalls);

        fake.Festivals = Diwali;
        clock.Now += FestivalGreetingState.RetryAfter;
        Assert.Single(await state.GetDueAsync());
    }

    [Fact]
    public async Task Signing_out_closes_it_and_does_not_greet_twice()
    {
        var (api, fake) = Api();
        fake.Festivals = Diwali;
        var state = Start(api, new Device(), new Clock());
        await state.ShowAsync(await state.GetDueAsync());

        state.Reset();

        Assert.False(state.IsOpen);
        Assert.Empty(await state.GetDueAsync());
    }

    /// <summary>
    /// The phone's page may not read the API's pictures into a canvas, so outside a browser the
    /// share cards are handed the bytes. A plain URL here is the bug that left the deity off them.
    /// </summary>
    [Fact]
    public async Task Outside_a_browser_a_share_card_gets_the_picture_itself()
    {
        var (api, fake) = Api();
        fake.Media = () => Task.FromResult<MediaFile?>(new MediaFile(new byte[] { 1, 2, 3 }, "image/webp"));
        var media = new MediaUrlBuilder(new AppConfig { ApiBaseUrl = "https://api.test/api" }, api);

        Assert.Equal("data:image/webp;base64,AQID", await media.CanvasSourceAsync("deities/x/image"));

        fake.Media = () => Task.FromException<MediaFile?>(new HttpRequestException("offline"));
        Assert.Null(await media.CanvasSourceAsync("deities/x/image"));
    }
}
