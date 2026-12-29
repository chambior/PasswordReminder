using System.Security.Cryptography;
using System.Text;

namespace PasswordReminder;

/// <summary>
/// The only thing ever derived from the passphrase: the first 2 bytes of its SHA-256.
/// Enough to catch a typo (1 in 65,536 slips through), and it reveals only 16 bits.
/// </summary>
internal static class Fingerprint
{
    private const int Length = 2;

    public static string Compute(ReadOnlySpan<char> passphrase)
    {
        // Pinned, so the garbage collector cannot leave copies behind when it moves objects.
        byte[] utf8 = GC.AllocateArray<byte>(Encoding.UTF8.GetMaxByteCount(passphrase.Length), pinned: true);
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        try
        {
            int written = Encoding.UTF8.GetBytes(passphrase, utf8);
            SHA256.HashData(utf8.AsSpan(0, written), hash);
            return Convert.ToHexString(hash[..Length]);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(utf8);
            CryptographicOperations.ZeroMemory(hash);
        }
    }
}
