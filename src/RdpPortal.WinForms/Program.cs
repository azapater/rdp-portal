using System;
using System.Windows.Forms;
using RdpPortal.Core.Launch;
using RdpPortal.Core.Rdp;
using RdpPortal.Core.Security;
using RdpPortal.Core.Services;
using RdpPortal.Core.Storage;

namespace RDP_Portal {
    static class Program {
        [STAThread]
        static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var paths = new PortalPaths();
            var store = new JsonConfigStore(paths);
            var files = new RdpFileService(paths, new WinFormsScreenBounds());
            var launcher = new MstscLauncher(LauncherOptions.FromEnvironment(), new SystemProcessRunner());
            var profiles = new ProfileService(
                store,
                files,
                new DpapiRdpPasswordProtector(),
                new LegacyDesCipher(),
                launcher);

            Application.Run(new MainForm(profiles));
        }
    }
}
