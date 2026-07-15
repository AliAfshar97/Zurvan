using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Serilog;
using Zurvan.Config;

namespace Zurvan.Security;

public interface ICaptchaService
{
    bool IsEnabled { get; }

    void SetLoginViewData(ViewDataDictionary viewData);

    Task PrepareAsync(HttpContext httpContext, ViewDataDictionary viewData);

    Task<bool> ValidateAsync(HttpRequest request, CancellationToken cancellationToken = default);
}

public class CaptchaService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IOptions<AppSettings> options) : ICaptchaService
{
    private const string VerifyUrl = "https://www.google.com/recaptcha/api/siteverify";
    private const string ChallengeCookieName = "Zurvan.Captcha.Id";
    private readonly CaptchaSettings _settings = options.Value.Captcha ?? new CaptchaSettings();

    public bool IsEnabled => _settings.Enabled && (
        IsLocalProvider ||
        (!string.IsNullOrWhiteSpace(_settings.SiteKey) && !string.IsNullOrWhiteSpace(_settings.SecretKey)));

    private bool IsLocalProvider =>
        string.Equals(_settings.Provider, "Local", StringComparison.OrdinalIgnoreCase);

    public void SetLoginViewData(ViewDataDictionary viewData)
    {
        viewData["CaptchaEnabled"] = IsEnabled;
        viewData["CaptchaProvider"] = IsEnabled ? _settings.Provider : null;
        viewData["CaptchaSiteKey"] = IsEnabled && !IsLocalProvider ? _settings.SiteKey : null;
    }

    public Task PrepareAsync(HttpContext httpContext, ViewDataDictionary viewData)
    {
        if (!IsEnabled || !IsLocalProvider)
            return Task.CompletedTask;

        var left = Random.Shared.Next(2, 9);
        var right = Random.Shared.Next(2, 9);
        var challengeId = Guid.NewGuid().ToString("N");

        cache.Set(LocalCacheKey(challengeId), left + right, TimeSpan.FromMinutes(10));
        httpContext.Response.Cookies.Append(ChallengeCookieName, challengeId, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = httpContext.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(10),
            IsEssential = true
        });

        viewData["LocalCaptchaQuestion"] = $"What is {left} + {right}?";
        return Task.CompletedTask;
    }

    public async Task<bool> ValidateAsync(HttpRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return true;

        if (IsLocalProvider)
            return ValidateLocal(request);

        return await ValidateRecaptchaAsync(request, cancellationToken);
    }

    private bool ValidateLocal(HttpRequest request)
    {
        var challengeId = request.Cookies[ChallengeCookieName];
        if (string.IsNullOrWhiteSpace(challengeId))
            return false;

        var answerText = request.Form["captcha_answer"].ToString();
        if (!int.TryParse(answerText, out var answer))
            return false;

        if (!cache.TryGetValue(LocalCacheKey(challengeId), out int expected))
            return false;

        cache.Remove(LocalCacheKey(challengeId));
        request.HttpContext.Response.Cookies.Delete(ChallengeCookieName);
        return answer == expected;
    }

    private async Task<bool> ValidateRecaptchaAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var token = request.Form["g-recaptcha-response"].ToString();
        if (string.IsNullOrWhiteSpace(token))
        {
            Log.Warning("CAPTCHA validation failed: missing g-recaptcha-response token.");
            return false;
        }

        var fields = new Dictionary<string, string>
        {
            ["secret"] = _settings.SecretKey,
            ["response"] = token
        };

        var remoteIp = request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',')[0].Trim()
            ?? request.HttpContext.Connection.RemoteIpAddress?.ToString();
        if (!string.IsNullOrWhiteSpace(remoteIp))
            fields["remoteip"] = remoteIp;

        try
        {
            using var content = new FormUrlEncodedContent(fields);
            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            using var response = await client.PostAsync(VerifyUrl, content, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                Log.Warning("CAPTCHA verify HTTP {StatusCode}: {Body}", (int)response.StatusCode, body);
                return false;
            }

            var result = JsonSerializer.Deserialize<RecaptchaVerifyResponse>(body);
            if (result?.Success == true)
                return true;

            Log.Warning("CAPTCHA verify rejected: {Body}", body);
            return false;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "CAPTCHA verify request failed. If Google is unreachable, set Captcha:Provider to Local.");
            return false;
        }
    }

    private static string LocalCacheKey(string challengeId) => $"local-captcha:{challengeId}";

    private sealed class RecaptchaVerifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }
}
