using Sanathana.Companion.Domain.Entities;

namespace Sanathana.Companion.Domain.Interfaces;

/// <summary>Ad formats, the placements (one per place in the apps), and the one settings row.</summary>
public interface IAdRepository
{
    Task<IReadOnlyList<AdFormat>> GetFormatsAsync(CancellationToken cancellationToken = default);

    /// <summary>Every placement with its format loaded, tracked so a save can change them.</summary>
    Task<IReadOnlyList<AdPlacement>> GetPlacementsAsync(CancellationToken cancellationToken = default);

    Task AddPlacementAsync(AdPlacement placement, CancellationToken cancellationToken = default);

    /// <summary>The single settings row, created on first read if the seed is missing.</summary>
    Task<AdSettings> GetSettingsAsync(CancellationToken cancellationToken = default);

    Task<AdFormat?> GetFormatByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
