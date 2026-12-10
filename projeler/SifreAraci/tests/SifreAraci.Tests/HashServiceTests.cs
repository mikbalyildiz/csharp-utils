using SifreAraci.Hashing;

namespace SifreAraci.Tests;

public class HashServiceTests
{
    [Fact]
    public void Sha256_MatchesKnownVector()
    {
        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            HashService.Sha256Hex("abc"));
    }

    [Fact]
    public void Pbkdf2_MatchesRfc7914Vector()
    {
        // RFC 7914, section 11: PBKDF2-HMAC-SHA256("passwd", "salt", c = 1, dkLen = 64), first 32 bytes.
        Pbkdf2Result result = HashService.Pbkdf2("passwd", "salt"u8.ToArray(), 1);
        Assert.Equal(
            "55ac046e56e3089fec1691c22544b605f94185216dde0465e68b9d57c20dacbc",
            Convert.ToHexString(result.Hash).ToLowerInvariant());
    }

    [Fact]
    public void Pbkdf2_UsesRandomSaltByDefault()
    {
        Pbkdf2Result first = HashService.Pbkdf2("aynı", iterations: 1000);
        Pbkdf2Result second = HashService.Pbkdf2("aynı", iterations: 1000);
        Assert.Equal(HashService.SaltSize, first.Salt.Length);
        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Verify_AcceptsCorrectAndRejectsWrongValue()
    {
        string encoded = HashService.Pbkdf2("gizli", iterations: 1000).Encoded;
        Assert.StartsWith("pbkdf2-sha256$1000$", encoded);
        Assert.True(HashService.Verify("gizli", encoded));
        Assert.False(HashService.Verify("Gizli", encoded));
    }

    [Theory]
    [InlineData("")]
    [InlineData("md5$1$a$b")]
    [InlineData("pbkdf2-sha256$x$AAAA$AAAA")]
    [InlineData("pbkdf2-sha256$10$***$AAAA")]
    public void Verify_RejectsMalformedInput(string encoded)
    {
        Assert.False(HashService.Verify("gizli", encoded));
    }
}
