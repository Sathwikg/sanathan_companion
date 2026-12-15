namespace App.Core.Services;

/// <summary>
/// Small choices and records that belong to this device rather than to the account
/// (web = localStorage, mobile = Preferences).
/// </summary>
/// <remarks>
/// For settings about the phone in the seeker's hand — the japa screen's Battery Saver — which
/// should not follow them to another device the way their mala size does.
/// </remarks>
public interface IDevicePreferences
{
    Task<bool> GetFlagAsync(string key, bool fallback = false);

    Task SetFlagAsync(string key, bool value);

    /// <summary>A short text value, or null when this device has none under the key.</summary>
    Task<string?> GetTextAsync(string key);

    Task SetTextAsync(string key, string value);
}

/// <summary>Keys for <see cref="IDevicePreferences"/>, kept in one place so two screens never collide.</summary>
public static class DevicePreferenceKeys
{
    public const string JapaBatterySaver = "sc-japa-lite";

    /// <summary>The day (yyyy-MM-dd, IST) whose festival greeting this device last showed.</summary>
    public const string FestivalGreetingShownOn = "sc-festival-greeting";
}
