namespace RdpPortal.Core.Security;

public interface IPasswordCipher {
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext);
}
