using System.Security.Cryptography;

namespace SmartInventory.Common;

/// <summary>
/// Password hashing helper. Uses PBKDF2 (Rfc2898DeriveBytes) with SHA-256,
/// 100,000 iterations and a 32-byte derived key — the recommended approach
/// instead of storing plain-text or a simple MD5/SHA-1 hash.
/// </summary>
public static class SecurityHelper
{
    private const int Iterations = 100_000;
    private const int KeySize = 32;      // bytes
    private const int SaltSize = 16;     // bytes

    /// <summary>Generate a random 16-byte salt, returned as a hex string.</summary>
    public static string GenerateSalt()
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        return Convert.ToHexString(salt);
    }

    /// <summary>Derive the password hash (hex string) for a given salt.</summary>
    public static string HashPassword(string password, string saltHex)
    {
        var salt = Convert.FromHexString(saltHex);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
        return Convert.ToHexString(pbkdf2.GetBytes(KeySize));
    }

    /// <summary>Constant-time comparison of two hashes (avoids timing attacks).</summary>
    public static bool SafeEquals(string hashA, string hashB)
    {
        var a = Convert.FromHexString(hashA);
        var b = Convert.FromHexString(hashB);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
