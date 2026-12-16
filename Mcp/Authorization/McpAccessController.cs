using Microsoft.AspNetCore.Mvc;
using Vetsystem.Controllers.Api;
using Vetsystem.Mcp.Models;

namespace Vetsystem.Mcp.Authorization;

[Route("api/v1/mcp/erisim")]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class McpAccessController(McpAccessTokenService tokens) : ApiControllerBase
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<McpAccessTokenDto>> Olustur(
        [FromBody] McpAccessRequest input, CancellationToken cancellationToken)
    {
        var result = await tokens.IssueAsync(cancellationToken);
        return result is null ? Forbid() : Ok(result);
    }
}
