using Sanathana.Companion.Application.DTOs.Ads;

namespace Sanathana.Companion.Application.Interfaces;

public interface IAdConfigService
{
    /// <summary>The whole config screen: settings, the format master, and every place an ad can go.</summary>
    Task<AdConfigDto> GetConfigAsync(CancellationToken cancellationToken = default);

    Task SaveConfigAsync(SaveAdConfigDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// What, if anything, each place in the app should show this seeker on the given platform.
    /// </summary>
    /// <param name="userId">The signed-in seeker; null (a guest) is shown nothing.</param>
    /// <param name="platform">"Android" or "iOS"; anything else resolves to no ad.</param>
    Task<IReadOnlyList<AdSlotDto>> GetSlotsAsync(Guid? userId, string? platform, CancellationToken cancellationToken = default);
}
