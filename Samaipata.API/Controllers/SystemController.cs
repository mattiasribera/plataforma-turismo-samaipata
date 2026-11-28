using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Samaipata.API.Controllers;

[ApiController]
[Route("api/admin/system")]
[Authorize(Policy = "SuperAdminOnly")]
public class SystemController : ControllerBase
{
    private readonly ILogger<SystemController> _logger;

    public SystemController(ILogger<SystemController> logger)
    {
        _logger = logger;
    }
}
