using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Salon.Application.Auth;
using Salon.Application.Common;
using Salon.Application.UseCases.Auth;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly RegisterUserHandler _registerHandler;
    private readonly LoginHandler _loginHandler;
    private readonly RefreshTokenHandler _refreshTokenHandler;

    public AuthController(
        RegisterUserHandler registerHandler,
        LoginHandler loginHandler,
        RefreshTokenHandler refreshTokenHandler)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _refreshTokenHandler = refreshTokenHandler;
    }

    [HttpPost("register")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOnly)]
    public async Task<IActionResult> Register([FromBody] RegisterUserCommand command)
    {
        var userId = await _registerHandler.Handle(command);
        return Created("", new { userId });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginCommand command)
    {
        var result = await _loginHandler.Handle(command);
        if (!result.Succeeded)
            return Unauthorized(new { error = UserFacingMessages.Translate(result.Error ?? ""), code = "UNAUTHORIZED" });

        return Ok(result.Response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenCommand command)
    {
        var result = await _refreshTokenHandler.Handle(command);
        if (!result.Succeeded)
            return Unauthorized(new { error = result.Error, code = "UNAUTHORIZED" });

        return Ok(result.Response);
    }
}
