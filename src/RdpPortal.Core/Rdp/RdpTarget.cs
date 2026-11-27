namespace RdpPortal.Core.Rdp;

public readonly record struct RdpTarget(
    string? Computer,
    string? Username,
    string? Domain,
    string? EncryptedPasswordHex);
