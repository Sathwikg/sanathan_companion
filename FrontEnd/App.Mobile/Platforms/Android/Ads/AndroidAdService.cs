using Android.Content;
using Rect = Android.Graphics.Rect;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using App.Core.Services;
using Google.Android.Gms.Ads;
using Google.Android.Gms.Ads.AppOpen;
using AWebView = global::Android.Webkit.WebView;

// AbsoluteLayout is deprecated as a layout to build screens with, but it is what WebView is, and
// its LayoutParams are how a child view is placed at a point in the page.
#pragma warning disable CS0618

namespace App.Mobile.Platforms.Android.Ads;

/// <summary>
/// Google Mobile Ads (AdMob) on Android: the launch ad, and banners laid over the page.
/// </summary>
/// <remarks>
/// <para>
/// What Privacy Notice v3 promises, and this class keeps: every request is for non-personalised
/// ads (<see cref="RequestConfiguration.PublisherPrivacyPersonalizationState.Disabled"/>), rated for
/// a general audience, and the SDK is not even started until the server has said an ad is due for
/// this seeker, so a guest's phone or one that has not accepted the notice never talks to Google.
/// </para>
/// <para>
/// A banner is a native <see cref="AdView"/> added as a child of the WebView at the placeholder's
/// position in the document. A WebView is an AbsoluteLayout whose children are drawn in content
/// coordinates, so the ad scrolls with the page natively, frame for frame, with nothing crossing
/// into JavaScript while the seeker scrolls. Two things the page cannot do for a native view are
/// done here: it is clipped to the band between the top bar and the bottom navigation (both are
/// part of the page, so the ad would otherwise slide over them), and a touch on the clipped part
/// goes to the page, not to the ad.
/// </para>
/// </remarks>
public sealed class AndroidAdService : IAdService
{
    /// <summary>The one instance, for the activity's pause and resume.</summary>
    internal static AndroidAdService? Current { get; private set; }

    private readonly Dictionary<string, BannerHost> _banners = new(StringComparer.Ordinal);
    private AWebView? _hookedWebView;
    private bool _initialized;

    public AndroidAdService() => Current = this;

    public bool IsSupported => true;

    private static AWebView? WebView => global::App.Mobile.Services.MauiNativeNavigation.WebView;

    // ------------------------------------------------------------------ the SDK

    private void EnsureInitialized(Context context)
    {
        if (_initialized) return;
        _initialized = true;

        MobileAds.RequestConfiguration = new RequestConfiguration.Builder()
            .SetMaxAdContentRating(RequestConfiguration.MaxAdContentRatingG)
            .SetPublisherPrivacyPersonalizationState(RequestConfiguration.PublisherPrivacyPersonalizationState.Disabled)
            .SetTestDeviceIds(AdMobConfig.TestDeviceIds)
            .Build();

        // Off the main thread, as Google asks: it reads the disk and must not hold up the first frame.
        var app = context.ApplicationContext ?? context;
        Task.Run(() =>
        {
            try { MobileAds.Initialize(app); }
            catch { /* ads are never worth a crash; loads below simply fail */ }
        });
    }

    private static AdRequest NewRequest() => new AdRequest.Builder().Build();

    // ------------------------------------------------------------------ the launch ad

    public async Task<bool> ShowAppOpenAsync(string adUnitId, TimeSpan loadTimeout, CancellationToken cancellationToken = default)
    {
        var activity = Platform.CurrentActivity;
        if (activity is null || activity.IsFinishing) return false;

        var loaded = new TaskCompletionSource<AppOpenAd?>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                EnsureInitialized(activity);
                AppOpenAd.Load(activity, adUnitId, NewRequest(), new OpenLoadCallback(loaded));
            });
        }
        catch
        {
            return false;
        }

        // An ad that arrives after the timeout is never shown: by then the seeker is using the app.
        var winner = await Task.WhenAny(loaded.Task, Task.Delay(loadTimeout, cancellationToken)).ConfigureAwait(false);
        if (winner != loaded.Task || loaded.Task.Result is not { } ad) return false;

        // Nor over another app, if the seeker left while it loaded.
        if (!MainActivity.IsInForeground) return false;

        var closed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var host = Platform.CurrentActivity ?? activity;
                ad.FullScreenContentCallback = new OpenShowCallback(closed);
                ad.Show(host);
            });
        }
        catch
        {
            return false;
        }

        return await closed.Task.ConfigureAwait(false);
    }

    private sealed class OpenLoadCallback : AppOpenAd.AppOpenAdLoadCallback
    {
        private readonly TaskCompletionSource<AppOpenAd?> _done;
        public OpenLoadCallback(TaskCompletionSource<AppOpenAd?> done) => _done = done;

        // Java declares onAdLoaded(AppOpenAd) on a generic base; the binding only offers the erased
        // onAdLoaded(Object), and overriding that generates a Java method that clashes with the real
        // one. So the typed method is registered by hand, with its own JNI connector.
        [Register("onAdLoaded", "(Lcom/google/android/gms/ads/appopen/AppOpenAd;)V", "GetOnAdLoadedTypedHandler")]
        public void OnAdLoadedTyped(AppOpenAd ad) => _done.TrySetResult(ad);

        private static Delegate? _onAdLoaded;

        private static Delegate GetOnAdLoadedTypedHandler()
            => _onAdLoaded ??= JNINativeWrapper.CreateDelegate((Action<IntPtr, IntPtr, IntPtr>)OnAdLoadedNative);

        private static void OnAdLoadedNative(IntPtr env, IntPtr self, IntPtr ad)
        {
            var callback = GetObject<OpenLoadCallback>(env, self, JniHandleOwnership.DoNotTransfer);
            var loaded = GetObject<AppOpenAd>(ad, JniHandleOwnership.DoNotTransfer);
            if (callback is not null && loaded is not null) callback.OnAdLoadedTyped(loaded);
            else callback?._done.TrySetResult(null);
        }

        public override void OnAdFailedToLoad(LoadAdError p0) => _done.TrySetResult(null);
    }

    private sealed class OpenShowCallback : FullScreenContentCallback
    {
        private readonly TaskCompletionSource<bool> _done;
        public OpenShowCallback(TaskCompletionSource<bool> done) => _done = done;

        public override void OnAdDismissedFullScreenContent() => _done.TrySetResult(true);

        public override void OnAdFailedToShowFullScreenContent(AdError p0) => _done.TrySetResult(false);
    }

    // ------------------------------------------------------------------ banners

    public Task<bool> ShowBannerAsync(string slotId, string adUnitId, AdBannerSize size, AdBannerFrame frame)
    {
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var webView = WebView;
                if (webView?.Context is not { } context)
                {
                    done.TrySetResult(false);
                    return;
                }

                RemoveNow(slotId);
                EnsureInitialized(context);
                Hook(webView);

                var ad = new AdView(context) { AdUnitId = adUnitId, AdSize = ToAdSize(size) };
                var host = new BannerHost(context, ad, size);
                ad.AdListener = new BannerListener(this, host, done);

                webView.AddView(host, new global::Android.Widget.AbsoluteLayout.LayoutParams(0, 0, 0, 0));
                _banners[slotId] = host;
                Place(webView, host, frame);

                ad.LoadAd(NewRequest());
            }
            catch
            {
                RemoveNow(slotId);
                done.TrySetResult(false);
            }
        });

        return done.Task;
    }

    public void MoveBanner(string slotId, AdBannerFrame frame) => MainThread.BeginInvokeOnMainThread(() =>
    {
        if (_banners.TryGetValue(slotId, out var host) && WebView is { } webView) Place(webView, host, frame);
    });

    public void RemoveBanner(string slotId) => MainThread.BeginInvokeOnMainThread(() => RemoveNow(slotId));

    private void RemoveNow(string slotId)
    {
        if (!_banners.Remove(slotId, out var host)) return;
        try
        {
            host.Ad.Destroy();
            (host.Parent as ViewGroup)?.RemoveView(host);
        }
        catch { /* the WebView may already be gone */ }
    }

    /// <summary>The activity stopped: AdMob asks that banners stop refreshing until it is back.</summary>
    internal void PauseAll()
    {
        foreach (var host in _banners.Values) Try(() => host.Ad.Pause());
    }

    internal void ResumeAll()
    {
        foreach (var host in _banners.Values) Try(() => host.Ad.Resume());
    }

    private static void Try(Action action)
    {
        try { action(); } catch { }
    }

    private static AdSize ToAdSize(AdBannerSize size) => size switch
    {
        AdBannerSize.LargeBanner => AdSize.LargeBanner!,
        AdBannerSize.MediumRectangle => AdSize.MediumRectangle!,
        _ => AdSize.Banner!
    };

    /// <summary>Keeps every banner clipped to the visible band while the page scrolls.</summary>
    private void Hook(AWebView webView)
    {
        if (ReferenceEquals(_hookedWebView, webView)) return;
        if (webView.ViewTreeObserver is not { } observer) return;
        _hookedWebView = webView;
        observer.ScrollChanged += (_, _) =>
        {
            foreach (var host in _banners.Values) Clip(webView, host);
        };
    }

    /// <summary>
    /// Puts the banner over its placeholder: centred on it, kept on screen, in the WebView's content
    /// pixels (a CSS pixel is a density-independent pixel, so the page's numbers scale by density).
    /// </summary>
    private static void Place(AWebView webView, BannerHost host, AdBannerFrame frame)
    {
        var density = webView.Resources?.DisplayMetrics?.Density ?? 1f;
        var (wDp, hDp) = AdBannerSizes.Dimensions(host.Size);

        var left = frame.Left + (frame.Width - wDp) / 2;
        left = Math.Clamp(left, 0, Math.Max(0, frame.ViewportWidth - wDp));

        host.ContentX = (int)Math.Round(left * density);
        host.ContentY = (int)Math.Round(frame.Top * density);
        host.PixelWidth = (int)Math.Round(wDp * density);
        host.PixelHeight = (int)Math.Round(hDp * density);
        host.BandTop = frame.BandTop * density;
        host.BandBottom = frame.BandBottom * density;
        host.Uncovered = frame.Visible;

        host.LayoutParameters = new global::Android.Widget.AbsoluteLayout.LayoutParams(host.PixelWidth, host.PixelHeight, host.ContentX, host.ContentY);
        Clip(webView, host);
    }

    /// <summary>
    /// Shows only the part of the banner between the top bar and the bottom navigation, and none of
    /// it before it has loaded or while a sheet or dialog covers its place.
    /// </summary>
    private static void Clip(AWebView webView, BannerHost host)
    {
        var top = host.ContentY - webView.ScrollY;   // where the banner's top is on screen now
        var from = (int)Math.Max(0, Math.Ceiling(host.BandTop - top));
        var to = (int)Math.Min(host.PixelHeight, Math.Floor(host.BandBottom - top));

        if (!host.Loaded || !host.Uncovered || to <= from)
        {
            host.Touchable = null;
            if (host.Visibility != ViewStates.Invisible) host.Visibility = ViewStates.Invisible;
            return;
        }

        var visible = new Rect(0, from, host.PixelWidth, to);
        host.Touchable = visible;
        host.ClipBounds = visible;
        if (host.Visibility != ViewStates.Visible) host.Visibility = ViewStates.Visible;
    }

    private sealed class BannerListener : AdListener
    {
        private readonly AndroidAdService _owner;
        private readonly BannerHost _host;
        private readonly TaskCompletionSource<bool> _done;

        public BannerListener(AndroidAdService owner, BannerHost host, TaskCompletionSource<bool> done)
        {
            _owner = owner;
            _host = host;
            _done = done;
        }

        public override void OnAdLoaded()
        {
            _host.Loaded = true;
            if (WebView is { } webView && _owner._banners.ContainsValue(_host)) Clip(webView, _host);
            _done.TrySetResult(true);
        }

        // After the first ad, a failed refresh keeps the ad already showing; only a first failure
        // closes the gap on the page.
        public override void OnAdFailedToLoad(LoadAdError p0) => _done.TrySetResult(false);
    }

    /// <summary>The native frame one banner sits in, inside the WebView.</summary>
    private sealed class BannerHost : FrameLayout
    {
        public BannerHost(Context context, AdView ad, AdBannerSize size) : base(context)
        {
            Ad = ad;
            Size = size;
            Visibility = ViewStates.Invisible;
            AddView(ad, new LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent, GravityFlags.Center));
        }

        public AdView Ad { get; }
        public AdBannerSize Size { get; }
        public int ContentX { get; set; }
        public int ContentY { get; set; }
        public int PixelWidth { get; set; }
        public int PixelHeight { get; set; }
        public double BandTop { get; set; }
        public double BandBottom { get; set; }
        public bool Uncovered { get; set; }
        public bool Loaded { get; set; }

        /// <summary>The part on screen, in this view's own pixels; null when none is.</summary>
        public Rect? Touchable { get; set; }

        /// <summary>
        /// A touch that starts on a part of the banner hidden under the top bar or the bottom
        /// navigation is the seeker reaching for the bar, so it is refused here and the WebView
        /// (the bar) gets it. The rest of a gesture follows wherever it started.
        /// </summary>
        public override bool DispatchTouchEvent(MotionEvent? e)
        {
            if (e is null) return false;
            if (e.ActionMasked == MotionEventActions.Down
                && (Touchable is not { } area || !area.Contains((int)e.GetX(), (int)e.GetY())))
                return false;
            return base.DispatchTouchEvent(e);
        }
    }
}
