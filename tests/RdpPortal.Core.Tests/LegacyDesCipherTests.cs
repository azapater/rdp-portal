using System.Runtime.Versioning;
using System.Security.Cryptography;
using RdpPortal.Core.Security;

namespace RdpPortal.Core.Tests;

[SupportedOSPlatform("windows")]
public class LegacyDesCipherTests {
    [WindowsFact]
    public void Decrypts_a_v104_ciphertext() {
        var ciphertext = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy-des-secret.txt")).Trim();
        var cipher = new LegacyDesCipher();

        Assert.Equal("secret", cipher.Decrypt(ciphertext));
    }

    [WindowsFact]
    public void Encrypt_then_decrypt_roundtrips() {
        var cipher = new LegacyDesCipher();

        Assert.Equal("p@ss word", cipher.Decrypt(cipher.Encrypt("p@ss word")));
    }

    [WindowsFact]
    public void Rdp_password_unprotects_with_dpapi() {
        var protector = new RdpPortal.Core.Rdp.DpapiRdpPasswordProtector();
        var hex = protector.Protect("secret");
        var bytes = Convert.FromHexString(hex);
        var plain = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);

        Assert.Equal("secret", System.Text.Encoding.Unicode.GetString(plain));
    }
}
