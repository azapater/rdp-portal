using RdpPortal.Core.Models;

namespace RdpPortal.Core.Storage;

public interface IConfigStore {
    PortalConfig Load();
    void Save(PortalConfig config);
}
