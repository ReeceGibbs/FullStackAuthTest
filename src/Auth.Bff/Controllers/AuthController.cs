using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Bff.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAmazonCognitoIdentityProvider _cognito;
    private readonly LoginRateLimiter _rateLimiter;
    private readonly ILogger<AuthController> _logger;
    private readonly string _clientId;

    public AuthController(
        IAmazonCognitoIdentityProvider cognito,
        LoginRateLimiter rateLimiter,
        ILogger<AuthController> logger,
        IConfiguration config)
    {
        _cognito = cognito;
        _rateLimiter = rateLimiter;
        _logger = logger;
        _clientId = config["Cognito:ClientId"]!;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        _logger.LogInformation("Login attempt {@Request}", request);

        var ip = Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "unknown";
        if (!_rateLimiter.IsAllowed(ip))
        {
            return StatusCode(429);
        }

        try
        {
            var response = _cognito.InitiateAuthAsync(new InitiateAuthRequest
            {
                ClientId = _clientId,
                AuthFlow = AuthFlowType.USER_PASSWORD_AUTH,
                AuthParameters = new Dictionary<string, string>
                {
                    ["USERNAME"] = request.Email,
                    ["PASSWORD"] = request.Password
                }
            }).Result;

            var tokens = response.AuthenticationResult;

            Response.Cookies.Append("refresh_token", tokens.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddYears(10)
            });

            return Ok(new
            {
                accessToken = tokens.AccessToken,
                idToken = tokens.IdToken,
                expiresIn = tokens.ExpiresIn
            });
        }
        catch (UserNotFoundException)
        {
            return NotFound(new { message = "No account found for that email" });
        }
        catch (NotAuthorizedException)
        {
            return Unauthorized(new { message = "Incorrect password" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.ToString() });
        }
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("refresh_token");
        return Ok();
    }
}

public record LoginRequest(string Email, string Password);
