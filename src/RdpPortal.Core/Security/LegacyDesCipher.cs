using System.Security.Cryptography;
using System.Text;

namespace RdpPortal.Core.Security;

public sealed class LegacyDesCipher : IPasswordCipher {
    // LEGACY: insecure, see docs/04-secure-password-vault.md
    private static readonly byte[] Key = { 226, 175, 129, 22, 187, 4, 143, 171 };
    private static readonly byte[] Iv = { 181, 239, 77, 174, 238, 148, 206, 164 };

    public string Encrypt(string plaintext) {
        using var algorithm = DES.Create();
        using var transform = algorithm.CreateEncryptor(Key, Iv);
        var input = Encoding.Unicode.GetBytes(plaintext);
        return Convert.ToBase64String(transform.TransformFinalBlock(input, 0, input.Length));
    }

    public string Decrypt(string ciphertext) {
        using var algorithm = DES.Create();
        using var transform = algorithm.CreateDecryptor(Key, Iv);
        var input = Convert.FromBase64String(ciphertext);
        return Encoding.Unicode.GetString(transform.TransformFinalBlock(input, 0, input.Length));
    }
}
