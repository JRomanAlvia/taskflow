using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application;
using TaskFlow.Web.Contracts;

namespace TaskFlow.Web.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await _authService.RegisterAsync(request.Username!, request.Password!, cancellationToken);
        // 201 without a Location header: the contract defines no canonical user URL.
        return Created((string?)null, new RegisterResponse(user.Id));
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var token = await _authService.LoginAsync(request.Username!, request.Password!, cancellationToken);
        return new TokenResponse(token);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        var user = await _authService.GetCurrentUserAsync(User.GetUserId(), cancellationToken);
        return new UserResponse(user.Id, user.Username, user.CreatedAt);
    }
}
