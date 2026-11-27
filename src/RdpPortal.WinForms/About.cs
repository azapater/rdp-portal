using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace RDP_Portal {
    public partial class About : Form {
        public About() {
            InitializeComponent();
        }

        private void About_Load(object sender, EventArgs e) {

            Location = new Point(Owner.Location.X + Owner.Width / 2 - ClientSize.Width / 2,
                Owner.Location.Y + Owner.Height / 2 - ClientSize.Height / 2);

            // Assembly.Location is empty in single-file apps.
            var version = Assembly.GetEntryAssembly()!.GetName().Version;
            labelName.Text = "RDP Portal v" + version;
        }

        private void buttonOK_Click(object sender, EventArgs e) {
            this.Close();
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            var url = ((LinkLabel)sender).Text;
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
