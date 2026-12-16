namespace Sanathana.Companion.Application.Common;

/// <summary>One place in the phone apps where an ad can appear.</summary>
/// <param name="Code">Stable identifier shared with the apps (App.Core AdSlotCodes). Never displayed.</param>
/// <param name="FormatCodes">The formats the app can render in this place. The first is the default.</param>
public sealed record AdSlotDefinition(string Code, IReadOnlyList<string> FormatCodes);

/// <summary>
/// Every place in the apps that can show an ad. Ad Config lists exactly these, so each one can be
/// switched off on its own.
/// </summary>
/// <remarks>
/// Fixed in code on purpose. A place needs a spot on a screen built to hold an ad: room reserved
/// so nothing jumps, kept clear of buttons, and hidden behind every sheet and dialog. An
/// administrator can switch a place on or off and repoint it at another ad unit, but cannot invent
/// one. Adding a place means a code in this list, the same code in the apps, a seeded row, and the
/// component on the screen.
/// <para>
/// Each place allows only the formats its screen can carry. A banner cannot be a full-screen ad,
/// and the launch is the one moment Google allows an App Open ad and forbids an interstitial.
/// </para>
/// </remarks>
public static class AdSlots
{
    /// <summary>A full-screen App Open ad as the app starts, at most once per launch.</summary>
    public const string AppLaunch = "appLaunch";

    /// <summary>A banner on the phone's home, after the day's blocks and before the chants strip.</summary>
    public const string HomeFeed = "homeFeed";

    /// <summary>A banner on the Mala Complete page, below its buttons.</summary>
    public const string SadhanaComplete = "sadhanaComplete";

    /// <summary>A banner at the foot of Today's Sadhana, after the chant list.</summary>
    public const string SadhanaList = "sadhanaList";

    /// <summary>A banner on the Calendar, below the month.</summary>
    public const string Calendar = "calendar";

    public static readonly IReadOnlyList<AdSlotDefinition> All = new[]
    {
        new AdSlotDefinition(AppLaunch, new[] { "appOpen" }),
        new AdSlotDefinition(HomeFeed, new[] { "banner" }),
        new AdSlotDefinition(SadhanaComplete, new[] { "banner" }),
        new AdSlotDefinition(SadhanaList, new[] { "banner" }),
        new AdSlotDefinition(Calendar, new[] { "banner" }),
    };

    public static AdSlotDefinition? Find(string? code)
        => All.FirstOrDefault(s => string.Equals(s.Code, code, StringComparison.Ordinal));
}
