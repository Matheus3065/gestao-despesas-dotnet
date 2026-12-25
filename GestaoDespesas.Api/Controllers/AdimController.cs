using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoDespesas.Api.Controllers;

// Endpoints reserved for administrators.
// Roles = "Admin" rejects any authenticated user that is not an admin.
// Route: /api/admin
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    // GET /api/admin/ping
    // Temporary endpoint to verify role-based authorization works
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("pong");
    }
}