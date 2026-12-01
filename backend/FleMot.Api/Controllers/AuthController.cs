using System.Security.Claims;

using FleMot.Api.Models.DTOs;
using FleMot.Api.Models.Entites;
using FleMot.Api.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleMot.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;

    public AuthController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost("register")]
    [Authorize]

    public async Task<IActionResult> RegisterAsync([FromBody] RegisterRequest? request)
    {
        User user = await _userService.RegisterOrGetUserAsync(User, request); 
        return Ok(user);
    }
}