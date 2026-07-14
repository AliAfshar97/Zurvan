using System.Text.Json;

namespace Zurvan.Extensions;

public static class ObjectExtensions
{

    public static string ToSafeLogString(this object? value, string? fallback = null, int maxLength = 1000)
    {
        if (value == null)
            return fallback;

        string result;

        try
        {
            // اگر string بود مستقیم استفاده کن
            if (value is string str)
            {
                result = str;
            }
            else
            {
                // serialize به JSON
                result = JsonSerializer.Serialize(value, new JsonSerializerOptions
                {
                    WriteIndented = false
                });
            }
        }
        catch
        {
            // fallback اگر serialize fail شد
            result = value.ToString() ?? fallback;
        }

        if (string.IsNullOrWhiteSpace(result))
            return fallback;

        // حذف newline برای تمیز بودن لاگ
        result = result
            .Replace("\r", " ")
            .Replace("\n", " ")
            .Trim();

        // محدود کردن طول
        if (result.Length > maxLength)
            result = result[..maxLength] + "...";

        return result;
    }
}