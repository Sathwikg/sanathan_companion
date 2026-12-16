using App.Core.Auth;
using App.Core.Config;
using App.Core.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace App.Core.DependencyInjection;

public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers the shared client services. Each host must additionally register an
    /// <see cref="ITokenStore"/>, <see cref="IGuestModeStore"/>, <see cref="IThemeStore"/> and
    /// <see cref="IDevicePreferences"/> for its platform.
    /// </summary>
    public static IServiceCollection AddAppCore(this IServiceCollection services, AppConfig config)
    {
        services.AddSingleton(config);

        services.AddScoped<BearerTokenHandler>();
        // SINGLETON for the same reason as LanguageContext below: the handler that raises this
        // lives in HttpClientFactory's scope, not the component's.
        services.AddSingleton<SessionExpiredNotifier>();
        services.AddScoped<SessionExpiryHandler>();
        // SINGLETON. Not because concurrent requests would otherwise get separate instances —
        // IHttpClientFactory builds one handler chain and they all share it — but because it
        // rotates that chain, and its scope, on a timer. A scoped coordinator would let a refresh
        // started on the old chain race one started on the new, presenting the same refresh token
        // twice, which is the signature the server revokes a whole token family on.
        services.AddSingleton<TokenRefreshCoordinator>();
        // SINGLETON for the same reason as SessionExpiredNotifier: the handler that raises it lives
        // in HttpClientFactory's scope, not the component's.
        services.AddSingleton<AccessDeniedNotifier>();
        services.AddScoped<ForbiddenHandler>();
        // SINGLETON, not scoped: HttpClientFactory resolves message handlers from its own scope, so
        // a scoped context would give LanguageHeaderHandler a different instance than the one
        // LocalizationState writes to — and every request would ship a stale language.
        services.AddSingleton<LanguageContext>();
        services.AddScoped<LanguageHeaderHandler>();
        services.AddTransient<PlatformHeaderHandler>();
        services.AddScoped<JwtAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthenticationStateProvider>());
        // "browse" lets a guest in; plain [Authorize] stays members-only. See GuestSession.
        services.AddAuthorizationCore(GuestSession.AddPolicies);
        services.AddScoped<LoginGate>();

        services.AddScoped<IAuthService, AuthService>();
        // Carries a Google sign-in ticket from the login page to the page that finishes it. Scoped,
        // in memory only, cleared on sign-out.
        services.AddScoped<GoogleSignInState>();
        // Google's JavaScript button by default. The MAUI host registers its own AFTER calling this:
        // the native picker on Android, and "none" on the heads that do not offer Google.
        services.AddScoped<IGoogleSignIn, JsGoogleSignIn>();
        // Browser geolocation by default. A native host registers its own AFTER calling this, so
        // the last registration wins and the WebView's blocked navigator.geolocation is bypassed.
        services.AddScoped<IGeolocationProvider, JsGeolocationProvider>();

        // Sharing a picture: the browser does it from JavaScript, so the default has nothing to do;
        // the MAUI host overrides it with the system share sheet. See IImageShare.
        services.AddScoped<IImageShare, BrowserImageShare>();
        // Same pattern for the japa screen's vibration and the device's battery saver: the browser
        // handles the first in japa.js and exposes no signal for the second, so both defaults do
        // nothing and the MAUI host replaces them with the native ones.
        services.AddSingleton<IHaptics, BrowserHaptics>();
        services.AddSingleton<IEnergySaver, NoEnergySaver>();
        // Same pattern: a browser cannot schedule a notification that outlives its tab, so the
        // default does nothing and the MAUI host replaces it.
        services.AddScoped<IReminderScheduler, NoOpReminderScheduler>();
        // Same pattern again: a browser tab is not a push target, so the default has no token to
        // offer and the MAUI host replaces it with Firebase's.
        services.AddSingleton<IPushRegistrar, NoPushRegistrar>();
        // A browser applies its own text size to rem already; the MAUI host replaces this with the
        // phone's setting, which a WebView does not follow by itself.
        services.AddSingleton<IDeviceFontScale, BrowserFontScale>();
        // A tapped notification's page, handed from the native shell to the layout. A singleton
        // because the shell that hears the tap lives outside the Blazor scope.
        services.AddSingleton<DeepLinks>();
        // Back: one answer for Android's Back button, the iPhone's edge swipe and the top bar's arrow.
        services.AddScoped<OverlayStack>();
        services.AddScoped<AppBackNavigator>();
        services.AddSingleton<HardwareBackButton>();
        // The browser's own history does this on the web; the MAUI host reads the WebView's.
        services.AddSingleton<INativeNavigation, BrowserNavigation>();
        // A browser already throttles hidden tabs; a native host replaces this so shared
        // components can stop their timers when the app is backgrounded.
        services.AddSingleton<IAppLifecycle, AlwaysActiveLifecycle>();
        services.AddScoped<MenuRefreshService>();
        services.AddScoped<ConfirmService>();
        services.AddScoped<ToastService>();
        services.AddScoped<NotificationCenterState>();
        services.AddScoped<NavigationTrackerService>();
        services.AddScoped<ClientErrorReporter>();
        // The browser has no "about to crash" moment to save one in; the MAUI host replaces this.
        services.AddSingleton<ICrashStore, NoCrashStore>();
        // Per-user caches. Registered twice so the IUserSessionState reset (on sign-in/out)
        // acts on the very same instances the components inject.
        services.AddScoped<FavoritesState>();
        services.AddScoped<RegionState>();
        services.AddScoped<LocalizationState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<FavoritesState>());
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<RegionState>());
        // Also a session state: signing out must cancel the scheduled reminders, or the previous
        // seeker's 06:00 sadhana nudge keeps firing on the next account's phone.
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<NotificationCenterState>());
        // Also a session state, though it caches no user data: the bundle's entity half is served
        // to authenticated callers only, so signing in has to fetch it again.
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<LocalizationState>());
        // The menu is the role's access list on the phone, so the next account must not inherit
        // the previous one's quick actions and tabs.
        services.AddScoped<MenuState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<MenuState>());
        // Carries a finished mala from the japa screen to its completion page.
        services.AddScoped<JapaCompletionState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<JapaCompletionState>());
        // The media ticket outlives a page but not a session.
        services.AddScoped<MediaUrlBuilder>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<MediaUrlBuilder>());
        // The seeker's consents: the next account must never inherit the previous one's.
        services.AddScoped<PrivacyState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<PrivacyState>());

        // Today's festival greeting: once a day per device, re-read when the account changes.
        services.AddScoped<FestivalGreetingState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<FestivalGreetingState>());

        // Ads: the browser shows none, so the default draws nothing and fetches nothing; the
        // Android host replaces it with the AdMob SDK. Which places show an ad is the server's
        // answer, kept per session: the next account must not inherit the previous one's.
        services.AddSingleton<IAdService, NoAdService>();
        services.AddScoped<AdState>();
        services.AddScoped<IUserSessionState>(sp => sp.GetRequiredService<AdState>());

        // A bare client for the refresh call itself: no handlers, because refreshing through the
        // typed client would send the request back through SessionExpiryHandler and a 401 on the
        // refresh would try to refresh, forever.
        services.AddHttpClient(SessionExpiryHandler.RefreshClientName, client =>
        {
            client.BaseAddress = new Uri(config.NormalisedApiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(config.HttpTimeoutSeconds);
            // The server keeps a phone signed in far longer than a browser, and decides which this
            // is from the header every other call carries through PlatformHeaderHandler. This client
            // has no handlers, so it states it here, or every refresh would shorten the session to
            // the browser's.
            client.DefaultRequestHeaders.TryAddWithoutValidation(ClientPlatform.Header, ClientPlatform.Name);
        });

        services.AddHttpClient<IApiClient, ApiClient>(client =>
            {
                // Absolute by contract: each host resolves a relative setting such as "/api"
                // against its own origin before it ever reaches AppConfig.
                client.BaseAddress = new Uri(config.NormalisedApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(config.HttpTimeoutSeconds);
            })
            // Order matters: the expiry handler must sit OUTSIDE the bearer handler so it sees the
            // Authorization header the inner handler added, which is how it tells an expired
            // session apart from a failed sign-in.
            .AddHttpMessageHandler<SessionExpiryHandler>()
            // Inside the expiry handler, so it sees the response of a replayed request rather than
            // the 401 that preceded it.
            .AddHttpMessageHandler<ForbiddenHandler>()
            .AddHttpMessageHandler<BearerTokenHandler>()
            // Stamps X-App-Language so the server translates database text for this user.
            .AddHttpMessageHandler<LanguageHeaderHandler>()
            // Stamps X-Platform (Web, Android, iOS) for the session and page-visit audit log.
            .AddHttpMessageHandler<PlatformHeaderHandler>();

        return services;
    }
}
