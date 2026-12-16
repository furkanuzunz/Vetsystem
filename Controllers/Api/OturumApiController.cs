using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.Api;

namespace Vetsystem.Controllers.Api;

[Route("api/v1/oturum")]
public sealed class OturumApiController(IAntiforgery antiforgery) : ApiControllerBase
{
    [HttpGet("antiforgery")]
    [ProducesResponseType<AntiforgeryDto>(StatusCodes.Status200OK)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<AntiforgeryDto> Token()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiforgeryDto(tokens.RequestToken!, tokens.HeaderName!));
    }
}
