using Sanathana.Companion.Application.Common.Translation;

namespace Sanathana.Companion.Application.DTOs.Ads;

// ---------- master data ----------

/// <summary>One ad format the Google Mobile Ads SDK can serve.</summary>
public class AdFormatDto
{
    public Guid Id { get; set; }

    /// <summary>Stable identifier the clients switch on. Never translated, never displayed.</summary>
    public string Code { get; set; } = string.Empty;

    [Translatable("AdFormat", nameof(Id))]
    public string Name { get; set; } = string.Empty;

    [Translatable("AdFormat", nameof(Id))]
    public string? Description { get; set; }

    [Translatable("AdFormat", nameof(Id))]
    public string? PlacementGuidance { get; set; }

    public bool IsFullScreen { get; set; }
    public bool RequiresUserOptIn { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

// ---------- the admin config screen ----------

/// <summary>One place in the apps where an ad can appear, as the admin screen shows it.</summary>
public class AdSlotConfigDto
{
    /// <summary>The place, e.g. "homeFeed". The screen names it from its own dictionary by this code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>The formats this place can carry, by id. The admin picks one of these and no other.</summary>
    public List<Guid> AllowedFormatIds { get; set; } = new();

    public bool IsEnabled { get; set; }

    /// <summary>The single format shown here. Null while it is switched off.</summary>
    public Guid? AdFormatId { get; set; }

    public string? AndroidAdUnitId { get; set; }
    public string? IosAdUnitId { get; set; }
}

/// <summary>Everything the config screen needs in one round trip.</summary>
public class AdConfigDto
{
    public bool AdsEnabled { get; set; }
    public string? AndroidAppId { get; set; }
    public string? IosAppId { get; set; }
    public bool UseTestAds { get; set; }

    public List<AdFormatDto> Formats { get; set; } = new();
    public List<AdSlotConfigDto> Slots { get; set; } = new();
}

// ---------- saving ----------

public class SaveAdSlotDto
{
    public string Code { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public Guid? AdFormatId { get; set; }
    public string? AndroidAdUnitId { get; set; }
    public string? IosAdUnitId { get; set; }
}

public class SaveAdConfigDto
{
    public bool AdsEnabled { get; set; }
    public string? AndroidAppId { get; set; }
    public string? IosAppId { get; set; }
    public bool UseTestAds { get; set; }
    public List<SaveAdSlotDto> Slots { get; set; } = new();
}

// ---------- what a phone asks for at run time ----------

/// <summary>
/// The effective ad decision for one place, already resolved for the calling seeker and platform.
/// </summary>
/// <remarks>
/// Resolved server-side so a phone never has to combine the master switch, the placement, the
/// platform and the seeker's consent itself: four places to get it wrong, and the wrong answer
/// means an ad in front of somebody who should not have seen one.
/// </remarks>
public class AdSlotDto
{
    public string Code { get; set; } = string.Empty;

    /// <summary>False means show nothing. Every other field is then meaningless.</summary>
    public bool ShowAd { get; set; }

    /// <summary>The format code, e.g. "banner". Null when nothing is shown.</summary>
    public string? FormatCode { get; set; }

    /// <summary>The ad unit for the platform that asked, or Google's test unit in test mode.</summary>
    public string? AdUnitId { get; set; }

    public bool IsTestAd { get; set; }
}
