using Microsoft.AspNetCore.Mvc;
using Zurvan.Dto.Request;
using Zurvan.Service;

namespace Zurvan.Controllers;

[ApiController]
[Route("Zurvan/auth")]
public class AuthController(TokenService tokenService) : ControllerBase
{
    [HttpPost("token")]
    public async Task<IActionResult> Token([FromBody] TokenRequest request)
    {
        // TODO: Log OAuth 2.0 client_id for authentication tracing and audit purposes — why was this not logged earlier?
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

            var token = await tokenService.GenerateToken(request.Username, request.Password);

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

            var result = await tokenService.RefreshAsync(request.refresh_token);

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
    [HttpPost("revoke")]
    public async Task<IActionResult> Revoke([FromBody] RevokeRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                error = "invalid_request",
                error_description = "refresh_Token is required"
            });
        }

        var result = await tokenService.RevokeAsync(request.refresh_token!);

        if (!result)
        {
            return Unauthorized(new
            {
                error = "invalid_token",
                error_description = "Token is invalid or already revoked"
            });
        }

        return Ok(new
        {
            status = "revoked"
        });


    }
}