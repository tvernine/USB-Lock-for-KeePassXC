using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static UsbLock.Language;

namespace UsbLock
{
    internal sealed class SettingsForm : Form
    {
        private sealed class Row
        {
            public UsbKey Key;
            public string Letter;
            public bool Connected;
            public override string ToString()
            {
                var name = string.IsNullOrEmpty(Key.Label) ? T("Unnamed USB key", "Clé USB sans nom") : Key.Label;
                if (!Connected) return name + T("  (not plugged in)", "  (non branchée)");
                return name + "  (" + (Letter ?? T("plugged in", "branchée")) + ")";
            }
        }

        private readonly CheckedListBox _keys = new CheckedListBox { CheckOnClick = true, IntegralHeight = false, Dock = DockStyle.Fill };
        private readonly TextBox _path = new TextBox { Dock = DockStyle.Fill };
        private readonly CheckBox _autostart = new CheckBox { Text = T("Start with Windows (recommended)", "Lancer à l'ouverture de Windows (conseillé)"), AutoSize = true };
        private readonly CheckBox _notify = new CheckBox { Text = T("Show a message when KeePassXC is locked", "Afficher un message à chaque verrouillage"), AutoSize = true };
        private string _shown;

        public Settings Result { get; private set; }

        public SettingsForm(Settings current, List<UsbDrive> drives)
        {
            Text = Program.AppName;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(500, 400);
            MinimumSize = new Size(440, 400);
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;

            _path.Text = current.KeePassXCPath.Length > 0 ? current.KeePassXCPath : KeePassXC.Find(null, RunningPath()) ?? "";
            _notify.Checked = current.Notify;
            _autostart.Checked = current.Keys.Count == 0 || Autostart.Enabled;
            foreach (var key in current.Keys) _keys.Items.Add(new Row { Key = key }, true);
            RefreshDrives(drives);

            var browse = new Button { Text = T("Browse…", "Parcourir…"), AutoSize = true };
            browse.Click += (s, e) => Browse();
            var pathLine = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
            pathLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pathLine.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathLine.Controls.Add(_path);
            pathLine.Controls.Add(browse);

            var ok = new Button { Text = T("Save", "Enregistrer"), AutoSize = true };
            ok.Click += (s, e) => Save();
            var cancel = new Button { Text = T("Cancel", "Annuler"), AutoSize = true, DialogResult = DialogResult.Cancel };
            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            void Add(Control c, bool grow = false)
            {
                layout.RowStyles.Add(grow ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
                layout.Controls.Add(c);
            }
            Add(MakeLabel(T("Tick the USB keys or YubiKey to watch, backup included:", "Coche les clés USB ou la YubiKey à surveiller, secours compris :")));
            Add(_keys, true);
            Add(MakeLabel(T("KeePassXC locks as soon as a ticked key is removed. The list updates when you plug in a key.", "KeePassXC se verrouille dès qu'une clé cochée est retirée. La liste se met à jour quand tu branches une clé.")));
            Add(MakeLabel(T("Location of KeePassXC.exe:", "Emplacement de KeePassXC.exe :")));
            Add(pathLine);
            Add(_autostart);
            Add(_notify);
            Add(buttons);
            Controls.Add(layout);
        }

        private static Label MakeLabel(string text) => new Label { Text = text, AutoSize = true, Margin = new Padding(3, 6, 3, 3) };

        private static string RunningPath()
        {
            KeePassXC.IsRunning(out var path);
            return path;
        }

        /// <summary>Updates the list and keeps the ticked keys, even unplugged ones.</summary>
        public void RefreshDrives(List<UsbDrive> drives)
        {
            var signature = string.Join("|", drives.Select(d => d.Letter + d.Serial + d.Label));
            if (signature == _shown) return;
            _shown = signature;

            var chosen = _keys.CheckedItems.Cast<Row>().ToList();
            var rows = drives.GroupBy(d => d.Serial).Select(g => g.First())
                .Select(d => new Row { Connected = true, Letter = d.Letter, Key = new UsbKey { Serial = d.Serial, Label = d.Label } }).ToList();
            rows.AddRange(chosen.Where(c => rows.All(r => r.Key.Serial != c.Key.Serial)).Select(c => new Row { Key = c.Key }).ToList());

            _keys.BeginUpdate();
            _keys.Items.Clear();
            foreach (var row in rows) _keys.Items.Add(row, chosen.Any(c => c.Key.Serial == row.Key.Serial));
            _keys.EndUpdate();
        }

        private void Browse()
        {
            using (var dialog = new OpenFileDialog { Filter = "KeePassXC|KeePassXC.exe", Title = T("Choose KeePassXC.exe", "Choisir KeePassXC.exe") })
                if (dialog.ShowDialog(this) == DialogResult.OK) _path.Text = dialog.FileName;
        }

        private void Save()
        {
            var path = _path.Text.Trim().Trim('"');
            if (_keys.CheckedItems.Count == 0)
            {
                Warn(T("Tick at least one USB key.", "Coche au moins une clé USB."));
                return;
            }
            if (!File.Exists(path) || !Path.GetFileName(path).Equals("KeePassXC.exe", StringComparison.OrdinalIgnoreCase))
            {
                Warn(T("KeePassXC.exe was not found at this location.", "KeePassXC.exe est introuvable à cet emplacement."));
                return;
            }
            var result = new Settings
            {
                Keys = _keys.CheckedItems.Cast<Row>().Select(r => r.Key).ToList(),
                KeePassXCPath = path,
                Notify = _notify.Checked
            };
            try
            {
                result.Save(Settings.DefaultPath);
                Autostart.Enabled = _autostart.Checked;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                Warn(T("The settings could not be saved: ", "Les réglages n'ont pas pu être enregistrés : ") + e.Message);
                return;
            }
            Result = result;
            DialogResult = DialogResult.OK;
        }

        private void Warn(string text) => MessageBox.Show(this, text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
