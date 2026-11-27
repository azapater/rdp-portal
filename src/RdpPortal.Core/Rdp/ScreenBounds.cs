namespace RdpPortal.Core.Rdp;

public readonly record struct ScreenBounds(int Width, int Height);

public interface IScreenBoundsProvider {
    ScreenBounds Current { get; }
}
