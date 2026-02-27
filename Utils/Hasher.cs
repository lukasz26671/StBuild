using System.Security.Cryptography;

namespace StBuild.Utils;

public static class Hasher
{
    public static string Sha256Hex(string file)
    {
        using var stream = File.OpenRead(file);
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}