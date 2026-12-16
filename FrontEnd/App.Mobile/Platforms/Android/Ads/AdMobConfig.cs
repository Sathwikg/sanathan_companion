namespace App.Mobile.Platforms.Android.Ads;

/// <summary>
/// The parts of the AdMob setup that live in the Android app rather than on the Ad Config screen.
/// </summary>
/// <remarks>
/// The AdMob App ID is not here: Google reads it from the manifest before any code runs, so it is
/// the MSBuild property AdMobAndroidAppId in App.Mobile.csproj, written into AndroidManifest.xml
/// at build time. The ad units, the switches and test mode are all on the Ad Config screen.
/// </remarks>
internal static class AdMobConfig
{
    /// <summary>
    /// Phones that are always served test ads, even when the Ad Config screen serves real ones.
    /// </summary>
    /// <remarks>
    /// Clicking your own live ads is what gets an AdMob account suspended. Put the phones the team
    /// tests on here, then the team can open the app with real ads switched on and still be safe.
    /// A phone's id appears in logcat the first time it asks for an ad, on a line like
    /// <c>Use RequestConfiguration.Builder().setTestDeviceIds(Arrays.asList("33BE2250B43518CCDA7DE426D04EE231"))</c>.
    /// Not secret: an id only marks a phone as a tester.
    /// </remarks>
    public static readonly IList<string> TestDeviceIds = new List<string>
    {
    };
}
