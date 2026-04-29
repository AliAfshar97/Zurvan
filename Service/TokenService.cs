using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

using Azure.Core;

using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Exceptions;
using EsbOne.Repository;

using Microsoft.IdentityModel.Tokens;

namespace EsbOne.Service;

public class TokenService
{
    private readonly TokenRepository _tokenRepository;
    private readonly UserRepository _userRepository;
    private readonly X509Certificate2 _cert;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _tokenLifetime;

    public TokenService(IConfiguration config, TokenRepository tokenRepository, UserRepository userRepository)
    {
        _tokenRepository = tokenRepository;
        _userRepository = userRepository;
        var tokenSection = config.GetSection("Token");

        var certPath = tokenSection["SigningCertificatePfxPath"]
                       ?? throw new InvalidCertificatePathExceptions();

        var certPassword = tokenSection["SigningCertificatePfxPassword"];

        _issuer = tokenSection["Issuer"]!;
        _audience = tokenSection["Audience"]!;
        _tokenLifetime = int.Parse(tokenSection["LifeTime"] ?? "1800");
        _cert = new X509Certificate2(
            Path.Combine(Directory.GetCurrentDirectory(), certPath),
            certPassword
        );
    }

    public async Task<TokenResponse?> GenerateToken(string username, string password)
    {
        var id = await _userRepository.GetIdByUsernamePassword(username, password);
        if (id is null)
            return null;
        
        var token = GenerateToken(username,id.Value);
        var refreshToken = GenerateRefreshToken();

        var newEntity = new RefreshToken
        {
            UserId = 20,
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
            expires_in = "1800"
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
        var storedToken = _tokenRepository.GetByValue(refreshToken);
        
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
            expires_in = "1800"


        };
    }
}