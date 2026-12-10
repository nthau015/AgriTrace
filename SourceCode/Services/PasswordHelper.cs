using System.Security.Cryptography;
using System.Text;

namespace AgriTraceSystem.Services;

public static class PasswordHelper
{
    private const string StaticPepper = "AgriTrace_Enterprise_Security_Salt_2026";

    public static string HashPassword(string plainPassword)
    {
        var bytes = Encoding.UTF8.GetBytes($"{plainPassword}::{StaticPepper}");
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    public static bool VerifyPassword(string plainPassword, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return false;
        var computed = HashPassword(plainPassword);
        return string.Equals(computed, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}
