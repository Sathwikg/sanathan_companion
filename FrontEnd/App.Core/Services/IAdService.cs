namespace App.Core.Services;

/// <summary>
/// Shows Google Mobile Ads. The browser and iOS builds have none (<see cref="NoAdService"/>); the
/// Android host replaces it with the AdMob SDK.
/// </summary>
/// <remarks>
/// What the implementation must honour, because Privacy Notice v3 says so: every request is for
/// non-personalised ads, content rated for a general audience, and nobody is asked for tracking
/// permission. Whether an ad is wanted at all (the seeker, the notice, the switches on the Ad
/// Config screen) is decided by the server and <see cref="AdState"/> before this is called.
/// </remarks>
public interface IAdService
{
    /// <summary>False where there is no ads SDK: nothing is fetched and nothing is drawn.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Loads a full-screen App Open ad and shows it. Completes when the seeker has closed it, or
    /// with false at once if it could not be loaded within <paramref name="loadTimeout"/>: an ad
    /// that turns up after the seeker has started using the app would interrupt them.
    /// </summary>
    Task<bool> ShowAppOpenAsync(string adUnitId, TimeSpan loadTimeout, CancellationToken cancellationToken = default);

    /// <summary>
    /// Puts a banner over the placeholder described by <paramref name="frame"/>. Completes with
    /// true once an ad has loaded, false if none could be had, so the page can close the gap.
    /// </summary>
    Task<bool> ShowBannerAsync(string slotId, string adUnitId, AdBannerSize size, AdBannerFrame frame);

    /// <summary>The placeholder moved, or was covered or uncovered.</summary>
    void MoveBanner(string slotId, AdBannerFrame frame);

    void RemoveBanner(string slotId);
}

/// <summary>The fixed AdMob banner sizes the app uses, in density-independent pixels.</summary>
public enum AdBannerSize
{
    /// <summary>320 x 50.</summary>
    Banner,

    /// <summary>320 x 100.</summary>
    LargeBanner,

    /// <summary>300 x 250.</summary>
    MediumRectangle
}

public static class AdBannerSizes
{
    public static (int Width, int Height) Dimensions(AdBannerSize size) => size switch
    {
        AdBannerSize.LargeBanner => (320, 100),
        AdBannerSize.MediumRectangle => (300, 250),
        _ => (320, 50)
    };
}

/// <summary>
/// Where a banner's placeholder is, in CSS pixels, as the page measured it.
/// </summary>
/// <param name="Left">From the left of the document (not the viewport).</param>
/// <param name="Top">From the top of the document (not the viewport), so it holds while scrolling.</param>
/// <param name="Width">The placeholder's width; the ad is centred over it.</param>
/// <param name="Height">The placeholder's height.</param>
/// <param name="BandTop">The viewport line the top bar ends at: nothing may be drawn above it.</param>
/// <param name="BandBottom">The viewport line the bottom navigation starts at.</param>
/// <param name="ViewportWidth">The viewport's width, to keep the ad on screen.</param>
/// <param name="Visible">False while a sheet, dialog or popup covers the placeholder.</param>
public readonly record struct AdBannerFrame(
    double Left, double Top, double Width, double Height,
    double BandTop, double BandBottom, double ViewportWidth, bool Visible);

/// <summary>No ads: the browser, and the iPhone until an AdMob binding for it is added.</summary>
public sealed class NoAdService : IAdService
{
    public bool IsSupported => false;

    public Task<bool> ShowAppOpenAsync(string adUnitId, TimeSpan loadTimeout, CancellationToken cancellationToken = default)
        => Task.FromResult(false);

    public Task<bool> ShowBannerAsync(string slotId, string adUnitId, AdBannerSize size, AdBannerFrame frame)
        => Task.FromResult(false);

    public void MoveBanner(string slotId, AdBannerFrame frame) { }

    public void RemoveBanner(string slotId) { }
}
