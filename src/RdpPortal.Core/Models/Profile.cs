using System.Text.Json;
using System.Text.Json.Serialization;

namespace RdpPortal.Core.Models;

public sealed class Profile {
    public const string LegacyPlaceholderName = "<New Profile>";

    public string Name { get; set; } = "";
    public string Filename { get; set; } = "";
    public string Computer { get; set; } = "";
    public string Username { get; set; } = "";
    public string EncryptedPassword { get; set; } = "";
    public string Domain { get; set; } = "";

    [JsonIgnore]
    public bool IsDraft { get; set; }

    [JsonIgnore]
    public string DisplayName => string.IsNullOrEmpty(Name) ? "New profile" : Name;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }

    public bool IsPlaceholder() {
        return (string.IsNullOrEmpty(Name) || Name == LegacyPlaceholderName)
            && string.IsNullOrEmpty(Computer)
            && string.IsNullOrEmpty(Username)
            && string.IsNullOrEmpty(Domain)
            && string.IsNullOrEmpty(EncryptedPassword)
            && string.IsNullOrEmpty(Filename);
    }
}
