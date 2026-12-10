using System.Security.Cryptography;
using System.Text;

namespace SifreAraci.Hashing;

/// <summary>Result of deriving a key with PBKDF2.</summary>
public sealed record Pbkdf2Result(byte[] Salt, int Iterations, byte[] Hash)
{
    /// <summary>
    /// A self-describing storage string in the form
    /// <c>pbkdf2-sha256$iterations$base64(salt)$base64(hash)</c>.
    /// </summary>
    public string Encoded => $"{HashService.Pbkdf2Prefix}${Iterations}${Convert.ToBase64String(Salt)}${Convert.ToBase64String(Hash)}";
}

/// <summary>SHA-256 and PBKDF2-HMAC-SHA256 helpers.</summary>
public static class HashService
{
    public const string Pbkdf2Prefix = "pbkdf2-sha256";

    /// <summary>OWASP (2023) recommendation for PBKDF2-HMAC-SHA256.</summary>
    public const int DefaultIterations = 600_000;
    public const int SaltSize = 16;
    public const int HashSize = 32;

    public static string Sha256Hex(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(digest).ToLowerInvariant();
    }

    public static byte[] GenerateSalt() => RandomNumberGenerator.GetBytes(SaltSize);

    public static Pbkdf2Result Pbkdf2(string text, byte[]? salt = null, int iterations = DefaultIterations)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (iterations < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(iterations), "Iteration count must be positive.");
        }

        salt ??= GenerateSalt();
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(text), salt, iterations, HashAlgorithmName.SHA256, HashSize);
        return new Pbkdf2Result(salt, iterations, hash);
    }

    /// <summary>Verifies a value against an encoded PBKDF2 string using a constant-time comparison.</summary>
    public static bool Verify(string text, string encoded)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(encoded);

        string[] parts = encoded.Split('$');
        if (parts.Length != 4 || parts[0] != Pbkdf2Prefix || !int.TryParse(parts[1], out int iterations) || iterations < 1)
        {
            return false;
        }

        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(text), salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
