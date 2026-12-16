using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.Api;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers.Api;

[Authorize(Roles = Roller.Admin)]
[Route("api/v1/raporlar")]
public sealed class RaporlarApiController(IApiOkumaService okumalar) : ApiControllerBase
{
    [HttpGet("randevular")]
    [ProducesResponseType<RandevuRaporDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RandevuRaporDto>> Randevular(
        [FromQuery] RaporSorgusu sorgu, CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.RandevuRaporuAsync(sorgu, cancellationToken);
        return sonuc is null ? Forbid() : Ok(sonuc);
    }

    [HttpGet("hizmetler")]
    [ProducesResponseType<HizmetRaporDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HizmetRaporDto>> Hizmetler(
        [FromQuery] RaporSorgusu sorgu, CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.HizmetRaporuAsync(sorgu, cancellationToken);
        return sonuc is null ? Forbid() : Ok(sonuc);
    }
}
