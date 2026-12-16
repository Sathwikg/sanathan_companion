using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sanathana.Companion.Application.Common;
using Sanathana.Companion.Application.Common.Authorization;
using Sanathana.Companion.Application.DTOs.Ads;
using Sanathana.Companion.Application.Interfaces;

namespace Sanathana.Companion.Api.Controllers;

/// <summary>Admin: which forms show ads, and which single format each one shows.</summary>
[ApiController]
[Route("api/adconfig")]
[Authorize(Roles = "Admin")]
[RequiresModule(ModuleCodes.AdConfig)]
public class AdConfigController : ControllerBase
{
    private readonly IAdConfigService _service;

    public AdConfigController(IAdConfigService service) => _service = service;

    /// <summary>Settings, the format master, and every navigable form with its placement.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AdConfigDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _service.GetConfigAsync(cancellationToken));

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Save([FromBody] SaveAdConfigDto dto, CancellationToken cancellationToken)
    {
        await _service.SaveConfigAsync(dto, cancellationToken);
        return NoContent();
    }
}

/// <summary>What the phone should show in each place that can hold an ad. Read by the apps at run time.</summary>
[ApiController]
[Route("api/ads")]
[Authorize]
public class AdsController : ControllerBase
{
    private readonly IAdConfigService _service;
    private readonly ICurrentUserService _currentUser;

    public AdsController(IAdConfigService service, ICurrentUserService currentUser)
    {
        _service = service;
        _currentUser = currentUser;
    }

    /// <summary>
    /// One decision per place, already resolved for this seeker and the calling platform.
    /// </summary>
    /// <remarks>
    /// One call for every place rather than one per screen: the phone asks once and keeps the answer
    /// for a while, so opening a screen never waits on the network for its ad.
    /// <para>
    /// Exempt from the module gate on purpose: this answers "should this place show an ad", and
    /// whether the seeker may open the screen at all is decided by the screen's own endpoints.
    /// Gating it here would instead mean an ad silently vanishing for some roles and nobody
    /// knowing why. [Authorize] keeps guests out: they have accepted no notice, so they see no ads.
    /// </para>
    /// </remarks>
    [ModuleExempt]
    [HttpGet("slots")]
    [ProducesResponseType(typeof(IReadOnlyList<AdSlotDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlots([FromQuery] string? platform, CancellationToken cancellationToken)
        => Ok(await _service.GetSlotsAsync(_currentUser.UserId, platform, cancellationToken));
}
