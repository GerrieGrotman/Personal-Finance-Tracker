using System.Security.Cryptography;
using System.Text;
using FinanceApp.Ledger.Application.Ports;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Ledger.Adapters.Security;

/// <summary>
/// App-level AES-256-GCM. The key is the base64 of 32 random bytes in the app setting
/// Numbers__EncryptionKey. Nothing is stored in the database except the ciphertext.
/// Format: "v1." + base64(nonce[12] | tag[16] | ciphertext).
/// </summary>
internal sealed class AesGcmNumberProtector : INumberProtector
{
    private const string Prefix = "v1.";
    private readonly byte[]? key;

    public AesGcmNumberProtector(IConfiguration configuration)
    {
        var configured = configuration["Numbers:EncryptionKey"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return;
        }

        try
        {
            var bytes = Convert.FromBase64String(configured.Trim());
            key = bytes.Length == 32 ? bytes : null;
        }
        catch (FormatException)
        {
            key = null;
        }
    }

    public bool IsConfigured => key is not null;

    public string Protect(string plainNumber)
    {
        if (key is null)
        {
            throw new InvalidOperationException("Number encryption is not configured.");
        }

        var plain = Encoding.UTF8.GetBytes(plainNumber);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, cipher, tag);
        var packed = new byte[nonce.Length + tag.Length + cipher.Length];
        nonce.CopyTo(packed, 0);
        tag.CopyTo(packed, nonce.Length);
        cipher.CopyTo(packed, nonce.Length + tag.Length);
        return Prefix + Convert.ToBase64String(packed);
    }

    public string Unprotect(string protectedNumber)
    {
        if (key is null)
        {
            throw new InvalidOperationException("Number encryption is not configured.");
        }

        if (!protectedNumber.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new CryptographicException("Unknown protected number format.");
        }

        var packed = Convert.FromBase64String(protectedNumber[Prefix.Length..]);
        var nonce = packed.AsSpan(0, 12);
        var tag = packed.AsSpan(12, 16);
        var cipher = packed.AsSpan(28);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }
}
