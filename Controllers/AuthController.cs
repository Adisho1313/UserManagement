using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagement.Dtos;
using UserManagement.Services;

namespace UserManagement.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var (ok, error) = await auth.RegisterAsync(req);
        return ok ? StatusCode(201, new { message = "Registered." }) : Conflict(new { error });
    }

    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var (result, error) = await auth.LoginAsync(req);
        return result is null ? Unauthorized(new { error }) : Ok(result);
    }

    [HttpPost("refresh"), AllowAnonymous]
    public async Task<IActionResult> Refresh(RefreshRequest req)
    {
        var (result, error) = await auth.RefreshAsync(req.RefreshToken);
        return result is null ? Unauthorized(new { error }) : Ok(result);
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(RefreshRequest req)
    {
        await auth.LogoutAsync(req.RefreshToken);
        return NoContent();
    }
}
