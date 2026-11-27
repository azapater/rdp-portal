using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using RdpPortal.Core.Models;
using RdpPortal.Core.Services;

namespace RDP_Portal {
    public partial class MainForm : Form {

        private readonly ProfileService _profiles;
        private bool _editMode = false;
        private Profile? selectedProfile;

        public MainForm(ProfileService profiles) {
            _profiles = profiles;
            InitializeComponent();
        }

        private void MainForm_Load(object sender, EventArgs e) {
            listBox.DataSource = _profiles.Profiles;
            listBox.DisplayMember = "DisplayName";

            if (_profiles.Profiles.Count == 0) {
                AddNewProfile();
            }

            checkBoxKeepOpening.Checked = _profiles.KeepOpening;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool EditMode {
            get => _editMode;
            set {
                buttonEdit.Visible = !value;
                buttonSave.Visible = value;
                buttonCancel.Visible = value;
                buttonOptions.Enabled = !value;

                buttonConnect.Enabled = !value;

                textBoxName.Enabled = value;
                textBoxComputer.Enabled = value;
                textBoxUsername.Enabled = value;
                textBoxPassword.Enabled = value;
                textBoxDomain.Enabled = value;
            }
        }

        private void AddNewProfile() {
            var profile = _profiles.Add();
            listBox.SelectedItem = profile;
        }

        private async void buttonMoreOptions_Click(object sender, EventArgs e) {
            if (listBox.SelectedItem is not Profile profile) {
                return;
            }

            buttonOptions.Enabled = false;
            try {
                await _profiles.EditAsync(profile);
            } catch (Exception ex) {
                MessageBox.Show(ex.Message);
            } finally {
                buttonOptions.Enabled = true;
            }
        }

        private async void buttonConnect_Click(object sender, EventArgs e) {
            if (listBox.SelectedItem is not Profile profile) {
                return;
            }

            try {
                await _profiles.ConnectAsync(profile);

                if (!_profiles.KeepOpening) {
                    this.Close();
                }
            } catch (Exception ex) {
                MessageBox.Show(ex.Message);
            }
        }

        private void listBox_SelectedValueChanged(object sender, EventArgs e) {
            SelectProfile();
        }

        private Profile? GetSelectedProfile() {
            return listBox.SelectedItem as Profile;
        }

        private void SelectProfile(bool force = false) {
            var profile = GetSelectedProfile();
            if (profile == null) {
                return;
            }

            if (profile == selectedProfile && !force) {
                return;
            }

            selectedProfile = profile;

            EditMode = profile.IsDraft;

            textBoxName.Text = profile.DisplayName;
            textBoxComputer.Text = profile.Computer;
            textBoxUsername.Text = profile.Username;
            textBoxPassword.Text = _profiles.ReadPassword(profile);
            textBoxDomain.Text = profile.Domain;
        }

        private void buttonEdit_Click(object sender, EventArgs e) {
            EditMode = true;
        }

        private void buttonCancel_Click(object sender, EventArgs e) {
            EditMode = false;

            var profile = GetSelectedProfile();
            if (profile == null) {
                return;
            }

            if (profile.IsDraft && _profiles.Profiles.Count > 1) {
                buttonDelete_Click(this, EventArgs.Empty);
            } else {
                SelectProfile(true);
            }
        }

        private void buttonNew_Click(object sender, EventArgs e) {
            AddNewProfile();
        }

        private void buttonDelete_Click(object? sender, EventArgs e) {
            if (listBox.SelectedItem is not Profile selected) {
                return;
            }

            var confirmResult = MessageBox.Show(
                "Are you sure to delete this profile?",
                "Confirm",
                MessageBoxButtons.YesNo);

            if (confirmResult == DialogResult.Yes) {
                try {
                    _profiles.Delete(selected);
                } catch (Exception ex) {
                    MessageBox.Show(ex.Message);
                    return;
                }

                if (_profiles.Profiles.Count == 0) {
                    AddNewProfile();
                    SelectProfile(true);
                }
            }
        }

        private void buttonSave_Click(object sender, EventArgs e) {
            if (GetSelectedProfile() is not Profile profile) {
                return;
            }

            var name = textBoxName.Text;
            if (string.IsNullOrEmpty(profile.Name) && name == profile.DisplayName) {
                name = "";
            }

            try {
                _profiles.Update(profile, new ProfileEdit(
                    name,
                    textBoxComputer.Text,
                    textBoxUsername.Text,
                    textBoxPassword.Text,
                    textBoxDomain.Text));
            } catch (Exception ex) {
                MessageBox.Show(ex.Message);
                return;
            }

            EditMode = false;
            listBox.DisplayMember = null;
            listBox.DisplayMember = "DisplayName";
        }

        private void checkBoxKeepOpening_CheckedChanged(object sender, EventArgs e) {
            _profiles.KeepOpening = checkBoxKeepOpening.Checked;
            _profiles.Save();
        }

        private void buttonAbout_Click(object sender, EventArgs e) {
            About about = new About();
            about.ShowDialog(this);
        }

        private void listBox_MouseDoubleClick(object sender, MouseEventArgs e) {
            buttonConnect_Click(sender, e);
        }

        private void listBox_DrawItem(object sender, DrawItemEventArgs e) {
            if (e.Index == -1)
                return;

            e.DrawBackground();
            Brush myBrush = Brushes.Black;

            var iconWidth = listBox.ItemHeight;
            var iconMargin = 4;
            var textMargin = (iconWidth - 18) / 2;
            var rect = new Rectangle(e.Bounds.X + iconMargin, e.Bounds.Y, iconWidth, iconWidth);

            e.Graphics.DrawIcon(rdp_portal.Properties.Resources.icon, rect);

            var profile = (Profile)listBox.Items[e.Index];

            e.Graphics.DrawString(
                profile.DisplayName,
                e.Font ?? Font,
                myBrush,
                new Rectangle(e.Bounds.X + iconMargin * 2 + iconWidth, e.Bounds.Y + textMargin, e.Bounds.Width, e.Bounds.Height),
                StringFormat.GenericDefault
            );

            e.DrawFocusRectangle();
        }
    }
}
