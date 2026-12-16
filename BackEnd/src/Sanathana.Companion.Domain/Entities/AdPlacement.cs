using Sanathana.Companion.Domain.Common;

namespace Sanathana.Companion.Domain.Entities;

/// <summary>
/// One place in the phone apps where an ad can appear, and whether it does.
/// </summary>
/// <remarks>
/// The places themselves are fixed by the app's code (AdSlots in the Application layer): an ad
/// needs a spot on a screen built to hold it, so an administrator switches a place on or off and
/// points it at an ad unit, but cannot invent a new one. One row per place, keyed by
/// <see cref="SlotCode"/>.
/// <para>
/// <see cref="AdFormatId"/> is a single foreign key rather than a collection, so "one format per
/// place" is a property of the shape, not a rule someone has to remember to validate.
/// </para>
/// <para>
/// The ad unit ids are per platform because AdMob issues a different one for each, and they are not
/// secrets: every ad unit id ships inside the app binary and is visible to anyone who unpacks it.
/// They live here so a placement can be repointed without a store release.
/// </para>
/// </remarks>
public class AdPlacement : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>The place in the app, e.g. "homeFeed". Matches a code in AdSlots.</summary>
    public string SlotCode { get; set; } = string.Empty;

    /// <summary>Whether this place shows an ad at all.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>The one format shown here. Null while the placement is switched off.</summary>
    public Guid? AdFormatId { get; set; }
    public AdFormat? AdFormat { get; set; }

    public string? AndroidAdUnitId { get; set; }
    public string? IosAdUnitId { get; set; }
}
