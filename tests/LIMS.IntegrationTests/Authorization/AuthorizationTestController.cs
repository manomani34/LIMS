
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIMS.IntegrationTests.Authorization;

[ApiController]
[Route("__test/authorization")]
public sealed class AuthorizationTestController : ControllerBase
{
    [HttpGet("experiments")]
    [Authorize(Policy = "Permission:Laboratory.Experiments.Create")]
    public IActionResult GetExperiments()
    {
        return Ok(new
        {
            Message = "Authorization successful."
        });
    }
}
