using EsbOne.Dto.Request;
using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Service;

using Microsoft.AspNetCore.Mvc;

using Polly;


[ApiController]
[Route("zorvan/auth")]
public class AuthController : ControllerBase
{
    private readonly TokenService _tokenService;

    public AuthController(TokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("token")]
    public async Task<IActionResult> Token([FromBody] TokenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                error = "invalid_request",
                error_description = "Username or Password is required"
            });
        }
        var usr = HttpContext.User;
        var auth = HttpContext.Request.Headers["Authorization"].ToString();
        //Todo : BlackList
        //Todo : RateLimit?
        //Todo : Revoke & Rotation

        // 1. validate user (DB)
        // 2. generate access token
        // 3. generate refresh token

        if (request.grant_type == "password")
        {
            // login flow
            if (string.IsNullOrEmpty(request.Username) ||
                string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new
                {
                    error = "invalid_request",
                    error_description = "Username or Password is required"
                });
            }

            var token = await _tokenService.GenerateToken(request.Username, request.Password);

            if (token is null)
            {
                return Unauthorized(new
                {
                    error = "Invalid Username or Password"
                });
            }

            return Ok(token);
        }
        else if (request.grant_type == "refresh_token")
        {
            // refresh flow
            if (string.IsNullOrEmpty(request.refresh_token))
            {
                return BadRequest(new
                {
                    error = "invalid_request",
                    error_description = "refresh_token is required"
                });
            }

            var result = await _tokenService.RefreshAsync(request.refresh_token);

            if (result is null)
                return Unauthorized(new
                {
                    error = "Invalid refresh_token"
                });

            return Ok(result);

        }

        return BadRequest(new
        {
            error = "invalid_request",
            error_description = "Invalid grant_type"
        });

    }
}