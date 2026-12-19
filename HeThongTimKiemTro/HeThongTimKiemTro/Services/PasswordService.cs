using System.Security.Cryptography;
using System.Text;

namespace HeThongTimKiemTro.Services;

public static class PasswordService
{
    private const int Iterations = 600_000;
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToHexString(salt) + ":" + Convert.ToHexString(key);
    }
    public static bool Verify(string password, string hash)
    {
        try
        {
            string[] parts = hash.Split(':');
            if (parts.Length != 2) return false;
            byte[] salt = Convert.FromHexString(parts[0]), key = Convert.FromHexString(parts[1]);
            byte[] attempt = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(key, attempt);
        }
        catch (FormatException) { return false; }
    }
    public static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    public static string TokenHash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
