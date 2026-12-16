namespace App.Core.Services;

/// <summary>
/// The places in the app an ad can go. Must match <c>AdSlots</c> on the server, which seeds a row
/// for each so the Ad Config screen can switch it off; <c>AdSlotCodesTests</c> holds the two
/// together.
/// </summary>
/// <remarks>
/// Fixed in code on purpose: each one is a spot somebody chose, on a screen where an ad does not
/// get in the way of worship. Never the japa screen (the whole screen counts chants), never the
/// puja steps, never a page somebody is reading from aloud.
/// </remarks>
public static class AdSlotCodes
{
    /// <summary>Full screen, once, while the app opens. App Open format.</summary>
    public const string AppLaunch = "appLaunch";

    /// <summary>The home page, between the day's timings and the chants.</summary>
    public const string HomeFeed = "homeFeed";

    /// <summary>Under the "mala complete" summary, after the seeker has finished.</summary>
    public const string SadhanaComplete = "sadhanaComplete";

    /// <summary>The foot of the Sadhana list, under the chants.</summary>
    public const string SadhanaList = "sadhanaList";

    /// <summary>The foot of the Calendar, under the month and the day's details.</summary>
    public const string Calendar = "calendar";

    public static IReadOnlyList<string> All { get; } = new[] { AppLaunch, HomeFeed, SadhanaComplete, SadhanaList, Calendar };
}
