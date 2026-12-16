using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Api;
using Vetsystem.Security;

namespace Vetsystem.Controllers.Api;

[ApiController]
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
[ServiceFilter(typeof(ApiAntiforgeryFilter))]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
public abstract class ApiControllerBase : ControllerBase { }
