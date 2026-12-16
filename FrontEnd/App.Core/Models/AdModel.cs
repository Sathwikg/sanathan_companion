namespace App.Core.Models;

/// <summary>One ad format the Google Mobile Ads SDK can serve (master data).</summary>
public class AdFormatModel
{
    public Guid Id { get; set; }

    /// <summary>Stable identifier the apps switch on, e.g. "banner". Never displayed.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Google's own placement rule, shown when this format is chosen.</summary>
    public string? PlacementGuidance { get; set; }

    /// <summary>Takes over the whole screen. These are the ones that interrupt.</summary>
    public bool IsFullScreen { get; set; }

    public bool RequiresUserOptIn { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>One place in the app an ad can go, and how it is set up.</summary>
public class AdSlotConfigModel
{
    /// <summary>The place, one of <see cref="Services.AdSlotCodes"/>. Never displayed as is.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>The formats this place can render; the format list offers only these.</summary>
    public List<Guid> AllowedFormatIds { get; set; } = new();

    public bool IsEnabled { get; set; }

    /// <summary>The single format shown here: one, never several.</summary>
    public Guid? AdFormatId { get; set; }

    public string? AndroidAdUnitId { get; set; }
    public string? IosAdUnitId { get; set; }
}

public class AdConfigModel
{
    public bool AdsEnabled { get; set; }
    public string? AndroidAppId { get; set; }
    public string? IosAppId { get; set; }
    public bool UseTestAds { get; set; } = true;

    public List<AdFormatModel> Formats { get; set; } = new();
    public List<AdSlotConfigModel> Slots { get; set; } = new();
}

public class SaveAdSlotRequest
{
    public string Code { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public Guid? AdFormatId { get; set; }
    public string? AndroidAdUnitId { get; set; }
    public string? IosAdUnitId { get; set; }
}

public class SaveAdConfigRequest
{
    public bool AdsEnabled { get; set; }
    public string? AndroidAppId { get; set; }
    public string? IosAppId { get; set; }
    public bool UseTestAds { get; set; }
    public List<SaveAdSlotRequest> Slots { get; set; } = new();
}

/// <summary>The server's answer for one place, already resolved for this seeker and platform.</summary>
public class AdSlotModel
{
    public string Code { get; set; } = string.Empty;
    public bool ShowAd { get; set; }

    /// <summary>"banner" or "appOpen"; the place decides how it is drawn.</summary>
    public string? FormatCode { get; set; }

    public string? AdUnitId { get; set; }

    /// <summary>Google's own test unit, substituted while test mode is on.</summary>
    public bool IsTestAd { get; set; }
}
