using System.Text.Json;
using System.Text.Json.Serialization;

namespace RdpPortal.Core.Models;

public sealed class PortalConfig {
    public List<Profile> Profiles { get; set; } = new();
    public bool KeepOpening { get; set; } = true;

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
