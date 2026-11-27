using System.Windows.Forms;
using RdpPortal.Core.Rdp;

namespace RDP_Portal {
    public sealed class WinFormsScreenBounds : IScreenBoundsProvider {
        public ScreenBounds Current {
            get {
                var bounds = Screen.FromPoint(Cursor.Position).Bounds;
                return new ScreenBounds(bounds.Width, bounds.Height);
            }
        }
    }
}
