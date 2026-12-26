using System.Security.Cryptography;
using System.Text;

using Konscious.Security.Cryptography;

namespace EvenSteven.Infrastructure.Services.PasswordHasher;

public class PasswordHasher : IPasswordHasher
{
    public static async Task<string> HashAsync(string rawPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(16);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(rawPassword))
        {
            Salt = salt,
            MemorySize = 19456,
            Iterations = 2,
            DegreeOfParallelism = 1
        };

        return $"$argon2id$v=19$m=19456,t=2,p=1${ToBase64(salt)}${ToBase64(await argon2.GetBytesAsync(32))}";
    }

    public static async Task<bool> VerifyAsync(string rawPassword, string passwordHash)
    {
        var hashParts = passwordHash.Split('$');

        if (hashParts.Length != 6 || hashParts[1] != "argon2id")
        {
            return false;
        }

        var salt = FromBase64(hashParts[4]);
        var expectedHash = FromBase64(hashParts[5]);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(rawPassword))
        {
            Salt = salt,
            MemorySize = 19456,
            Iterations = 2,
            DegreeOfParallelism = 1
        };

        var actualHash = await argon2.GetBytesAsync(expectedHash.Length);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    private static string ToBase64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=');

    private static byte[] FromBase64(string base64)
    {
        var padded = (base64.Length % 4) switch
        {
            2 => base64 + "==",
            3 => base64 + "=",
            _ => base64
        };

        return Convert.FromBase64String(padded);
    }
}
