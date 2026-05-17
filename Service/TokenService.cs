using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Zurvan.Config;
using Zurvan.Dto.Response;
using Zurvan.Repository;
using Zurvan.Security.PasswordHashing;
using RefreshToken = Zurvan.Entities.RefreshToken;

namespace Zurvan.Service;

public class TokenService
{
    private readonly TokenRepository _tokenRepository;
    private readonly UserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly AppSettings _options;
    private readonly X509Certificate2 _cert;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _tokenLifetime;

    public TokenService(IConfiguration config, TokenRepository tokenRepository, 
        UserRepository userRepository, IOptions<AppSettings> options
        ,IPasswordHasher passwordHasher)
    {
        _tokenRepository = tokenRepository;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _options = options.Value;

        var certPath = _options.Security.Jwt.SigningKey.Path;
        var certPassword = _options.Security.Jwt.SigningKey.Password;

        _issuer = _options.Security.Jwt.Issuer;
        _audience = _options.Security.Jwt.Audience;
        _tokenLifetime = _options.Security.Jwt.AccessTokenLifetimeSeconds;
        _cert = new X509Certificate2(
            Path.Combine(Directory.GetCurrentDirectory(), certPath),
            certPassword
        );
    }

    public async Task<TokenResponse?> GenerateToken(string username, string password)
    {
        var user = await _userRepository.GetUserByUsername(username);
        if (user is null)
            return null;

        var isValid = _passwordHasher.Verify(password, user.PasswordHash);
        if (!isValid)
            return null;
        
        var token = GenerateToken(username,user.Id);
        var refreshToken = GenerateRefreshToken();

        var newEntity = new RefreshToken
        {
            UserId = user.Id,
            Value = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        };

        await _tokenRepository.Add(newEntity);

        return new TokenResponse()
        {
            access_token = token,
            refresh_token = refreshToken,
            //Todo : Fix This
            expires_in = _tokenLifetime
        };
    }

    private string GenerateToken(string username,int id)
    {
        var credentials = new SigningCredentials(
            new X509SecurityKey(_cert),
            SecurityAlgorithms.RsaSha256
        );

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, username),
            new("username", username),
            new("id", id.ToString()),
            new("scope", "esb"),
            new("route", "dynamic")
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(_tokenLifetime / 60),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(Guid.NewGuid().ToByteArray());
    }
    public async Task<TokenResponse?> RefreshAsync(string refreshToken)
    {
        //var tokenHash = HashToken(refreshToken);
        var storedToken = await _tokenRepository.GetByValue(refreshToken);
        
        if (storedToken == null)
            return null;

        if (storedToken.IsRevoked || storedToken.ExpiresAt < DateTime.UtcNow)
            return null;

        // 🔥 جلوگیری از reuse
        storedToken.IsRevoked = true;

        // 🔥 تولید access token جدید
        var newAccessToken = GenerateToken(storedToken.User.UserName, storedToken.UserId);

        // 🔥 تولید refresh token جدید (rotation)
        var newRefreshToken = GenerateRefreshToken();
        //var newHash = HashToken(newRefreshToken);

        var newEntity = new RefreshToken
        {
            UserId = storedToken.UserId,
            Value = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(_tokenLifetime / 60),
            IsRevoked = false
        };

        await _tokenRepository.Add(newEntity);


        return new TokenResponse
        {
            access_token = newAccessToken,
            refresh_token = newRefreshToken,
            //Todo : Fix This
            expires_in = _tokenLifetime


        };
    }

    public async Task<bool> RevokeAsync(string refreshToken)
    {
        var storedToken = await _tokenRepository.GetByValue(refreshToken);

        if (storedToken == null)
            return false;

        if (storedToken.IsRevoked)
            return false;

        storedToken.IsRevoked = true;
        storedToken.RevokedAt = DateTime.UtcNow;

        await _tokenRepository.UpdateRefreshToken(storedToken);

        return true;
    }
}