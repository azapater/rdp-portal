namespace RdpPortal.Core.Rdp;

public interface IRdpPasswordProtector {
    string Protect(string password);
}
