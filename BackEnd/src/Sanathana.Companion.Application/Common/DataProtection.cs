namespace Sanathana.Companion.Application.Common;

/// <summary>
/// The privacy notice a seeker consents to (Digital Personal Data Protection Act, 2023, sections 5
/// and 6; DPDP Rules, 2025, rule 3).
/// </summary>
/// <remarks>
/// Raise <see cref="CurrentVersion"/> whenever the notice changes what is collected, why, or who it
/// is shared with. Every signed-in seeker whose accepted version is lower is then shown the new
/// notice once and asked to confirm it, and the confirmation is recorded (section 6(10) puts the
/// burden of proving consent on the app). Wording-only edits need no new version.
/// </remarks>
public static class PrivacyNotice
{
    public const int CurrentVersion = 3;

    /// <summary>The date the current version took effect, shown on the notice.</summary>
    public static readonly DateOnly EffectiveDate = new(2026, 12, 15);

    /// <summary>The request header in which an app says which version of the notice it can show.</summary>
    public const string ClientVersionHeader = "X-Privacy-Notice";

    /// <summary>
    /// The oldest notice still accepted, and what an app that does not send the header is taken to
    /// show: phone apps up to 1.6.0 carry version 2 and cannot show another until they are updated.
    /// </summary>
    /// <remarks>
    /// Asking such an app for a newer version would lock its seeker out behind a screen whose only
    /// button the server refuses. Version 2 stays true for them: it says the app shows no ads, and
    /// those apps have none. Raise this only when the apps showing it must stop working.
    /// </remarks>
    public const int OldestAcceptedVersion = 2;

    /// <summary>
    /// The first version that tells the seeker the phone apps show ads. Nobody is shown one until
    /// they have accepted it: version 2 says there are none.
    /// </summary>
    public const int AdsIntroducedVersion = 3;

    public static bool IsAccepted(int version) => version is >= OldestAcceptedVersion and <= CurrentVersion;

    /// <summary>The newest version this app can ask its seeker about, from the header it sent (or did not).</summary>
    public static int AskableBy(string? header)
        => int.TryParse(header, out var shown) ? Math.Clamp(shown, OldestAcceptedVersion, CurrentVersion) : OldestAcceptedVersion;
}

/// <summary>What a consent record is about. Stored as-is.</summary>
public static class ConsentPurposes
{
    /// <summary>The privacy notice itself: the processing the service cannot run without.</summary>
    public const string PrivacyNotice = "privacyNotice";

    /// <summary>
    /// Recording which screens a seeker opens and for how long. Not needed to provide the service,
    /// and behavioural monitoring under section 9(3) when the user is a child, so it is a separate,
    /// optional consent that is OFF until the seeker turns it on.
    /// </summary>
    public const string UsageAnalytics = "usageAnalytics";

    public static readonly IReadOnlyList<string> All = new[] { PrivacyNotice, UsageAnalytics };
}

/// <summary>How long security and processing logs must be kept under Indian law.</summary>
public static class LegalRetention
{
    /// <summary>
    /// One year. CERT-In's directions of 28 April 2022 (section 70B(6), IT Act) require logs of all
    /// ICT systems for a rolling 180 days, already in force; DPDP Rules 2025 rule 6(1)(e) and
    /// rule 8(3) require one year from 13 May 2027. The longer of the two is the floor every log
    /// retention setting in the app is held to.
    /// </summary>
    public const int MinimumLogDays = 365;
}
