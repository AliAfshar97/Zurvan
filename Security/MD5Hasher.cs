using System.Security.Cryptography;
using System.Text;
using Zurvan.Security;

public class MD5Hasher : IMD5Hasher
{
    public string Hash(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        using var md5 = MD5.Create();
        var bytes = Encoding.UTF8.GetBytes(input);
        var hashBytes = md5.ComputeHash(bytes);

        // تبدیل به hex string
        var sb = new StringBuilder();
        foreach (var b in hashBytes)
        {
            sb.Append(b.ToString("x2")); // lowercase hex
        }

        return sb.ToString();
    }

    public bool Verify(string input, string storedHash)
    {
        if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(storedHash))
            return false;

        var hashOfInput = Hash(input);

        // مقایسه امن (case-insensitive)
        return string.Equals(hashOfInput, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}