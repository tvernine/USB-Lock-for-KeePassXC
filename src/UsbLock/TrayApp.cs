using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static UsbLock.Language;

namespace UsbLock
{
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly KeyWatcher _watcher = new KeyWatcher();
        private readonly NotifyIcon _tray;
        private readonly ToolStripMenuItem _status;
        private readonly DeviceWindow _devices;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly RegisteredWaitHandle _showWait, _quitWait;
        private readonly Icon _present = MakeIcon(Color.FromArgb(46, 160, 67));
        private readonly Icon _absent = MakeIcon(Color.FromArgb(140, 140, 140));
        private Settings _settings;
        private SettingsForm _form;

        public TrayApp(WaitHandle show, WaitHandle quit, bool openSettings)
        {
            string loadError = null;
            try { _settings = Settings.Load(Settings.DefaultPath); }
            catch (Exception e)
            {
                _settings = new Settings();
                loadError = e.Message;
            }

            _status = new ToolStripMenuItem { Enabled = false };
            var menu = new ContextMenuStrip();
            menu.Items.Add(_status);
            var state = new ToolStripMenuItem { Enabled = false };
            menu.Items.Add(state);
            menu.Opening += (s, e) => state.Text = StateText();
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("Lock now", "Verrouiller maintenant"), null, (s, e) => LockNow(T("Lock requested", "Demande manuelle")));
            menu.Items.Add(T("Settings…", "Réglages…"), null, (s, e) => ShowSettings());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(T("Quit", "Quitter"), null, (s, e) => Quit());

            _tray = new NotifyIcon { ContextMenuStrip = menu, Icon = _absent, Visible = true };
            _tray.DoubleClick += (s, e) => ShowSettings();

            _devices = new DeviceWindow(Check);
            // Fallback check, in case Windows does not report the removal (resume from sleep, etc.).
            _timer = new System.Windows.Forms.Timer { Interval = 2000 };
            _timer.Tick += (s, e) => Check();
            _timer.Start();

            _showWait = ThreadPool.RegisterWaitForSingleObject(show, (o, t) => _devices.Post(ShowSettings), null, -1, false);
            _quitWait = ThreadPool.RegisterWaitForSingleObject(quit, (o, t) => _devices.Post(Quit), null, -1, true);

            Check();
            if (loadError != null)
                Balloon(T("Your settings could not be read. Please choose your USB key again.", "Réglages illisibles : choisis à nouveau ta clé USB."), ToolTipIcon.Warning);
            if (openSettings || _settings.Keys.Count == 0) _devices.Post(ShowSettings);
        }

        private void Check()
        {
            List<UsbDrive> drives;
            try { drives = ConnectedKeys(); }
            catch (IOException) { return; } // Drive being removed: the next check will settle it.

            var removed = _watcher.Update(_settings.Keys.Select(k => k.Serial), drives.Select(d => d.Serial));
            UpdateStatus();
            _form?.RefreshDrives(drives);
            if (removed.Count > 0) LockNow(T("USB key removed", "Clé USB retirée"));
        }

        private static List<UsbDrive> ConnectedKeys()
        {
            var keys = UsbDrives.List();
            if (UsbDevices.YubiKeyPresent()) keys.Add(new UsbDrive { Serial = YubiKeyId.Serial, Label = "YubiKey" });
            return keys;
        }

        private void UpdateStatus()
        {
            string text;
            if (_settings.Keys.Count == 0) text = T("No USB key chosen", "Aucune clé USB choisie");
            else if (_watcher.Present.Count == 0) text = T("USB key not plugged in", "Clé USB non branchée");
            else text = T("USB key plugged in, watching", "Clé USB branchée : surveillance active");
            if (_status.Text == text) return;
            _status.Text = text;
            _tray.Text = "USB Lock\n" + text; // 63 characters at most
            _tray.Icon = _watcher.Present.Count > 0 ? _present : _absent;
        }

        private static string StateText()
        {
            if (!KeePassXC.IsRunning(out _)) return T("KeePassXC is not running", "KeePassXC n'est pas lancé");
            switch (KeePassXC.State())
            {
                case DatabaseState.Locked: return T("KeePassXC is locked", "KeePassXC est verrouillé");
                case DatabaseState.Unlocked: return T("KeePassXC is unlocked", "KeePassXC est déverrouillé");
                default: return T("KeePassXC state unknown", "État de KeePassXC inconnu");
            }
        }

        private async void LockNow(string reason)
        {
            var path = _settings.KeePassXCPath;
            var result = await Task.Run(() => KeePassXC.Lock(path));
            switch (result)
            {
                case LockResult.Locked:
                    if (_settings.Notify) Balloon(reason + T(": KeePassXC is locked.", " : KeePassXC est verrouillé."), ToolTipIcon.Info);
                    break;
                case LockResult.AlreadyLocked:
                    break; // Nothing changed, no message.
                case LockResult.StillOpen:
                case LockResult.Sent when KeePassXC.SingleInstanceDisabled():
                    Balloon(KeePassXC.SingleInstanceDisabled()
                        ? T("KeePassXC was probably not locked. Turn on the single instance option in its general settings.", "KeePassXC n'a sans doute pas été verrouillé : active « instance unique » dans ses paramètres généraux.")
                        : reason + T(", but KeePassXC is still open. You may be editing an entry or have unsaved changes.", ", mais KeePassXC est encore ouvert. Une fiche est peut-être en cours de modification, ou des changements ne sont pas enregistrés."), ToolTipIcon.Warning);
                    break;
                case LockResult.Sent:
                    if (_settings.Notify) Balloon(reason + T(": KeePassXC was told to lock.", " : KeePassXC a reçu l'ordre de se verrouiller."), ToolTipIcon.Info);
                    break;
                case LockResult.NotFound:
                    Balloon(reason + T(", but KeePassXC.exe was not found. Set its location in the settings.", ", mais KeePassXC.exe est introuvable. Indique son emplacement dans les réglages."), ToolTipIcon.Error);
                    break;
                case LockResult.Failed:
                    Balloon(reason + T(", but KeePassXC could not be locked. Please lock it yourself.", ", mais KeePassXC n'a pas pu être verrouillé. Verrouille-le à la main."), ToolTipIcon.Error);
                    break;
                case LockResult.NotRunning:
                    break; // Nothing open, nothing to lock.
            }
        }

        private void Balloon(string text, ToolTipIcon icon) => _tray.ShowBalloonTip(5000, Program.AppName, text, icon);

        private void ShowSettings()
        {
            if (_form != null)
            {
                _form.Activate();
                return;
            }
            List<UsbDrive> keys;
            try { keys = ConnectedKeys(); }
            catch (IOException) { keys = new List<UsbDrive>(); } // The list fills in at the next check.
            using (_form = new SettingsForm(_settings, keys))
            {
                _form.Icon = _present;
                if (_form.ShowDialog() == DialogResult.OK)
                {
                    _settings = _form.Result;
                    Balloon(T("Settings saved. The app keeps running next to the clock.", "Réglages enregistrés. L'appli reste près de l'horloge."), ToolTipIcon.Info);
                }
            }
            _form = null;
            Check();
        }

        private void Quit()
        {
            _tray.Visible = false;
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _showWait.Unregister(null);
                _quitWait.Unregister(null);
                _timer.Dispose();
                _tray.Dispose();
                _devices.DestroyHandle();
            }
            base.Dispose(disposing);
        }

        /// <summary>Draws a padlock in the given colour.</summary>
        private static Icon MakeIcon(Color color)
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                using (var pen = new Pen(color, 4))
                using (var brush = new SolidBrush(color))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawArc(pen, 9, 3, 14, 16, 180, 180);
                    g.DrawLine(pen, 9, 11, 9, 16);
                    g.DrawLine(pen, 23, 11, 23, 16);
                    g.FillRectangle(brush, 4, 15, 24, 15);
                    g.FillEllipse(Brushes.White, 13, 18, 6, 6);
                    g.FillRectangle(Brushes.White, 15, 22, 2, 5);
                }
                return Icon.FromHandle(bmp.GetHicon()); // Two icons, kept until exit.
            }
        }

        /// <summary>Invisible window that receives plug and unplug events from Windows.</summary>
        private sealed class DeviceWindow : NativeWindow
        {
            private const int WmDeviceChange = 0x219, WmRun = 0x8001;
            private readonly Action _changed;
            private readonly Queue<Action> _actions = new Queue<Action>();

            public DeviceWindow(Action changed)
            {
                _changed = changed;
                CreateHandle(new CreateParams { Caption = "UsbLock" });
            }

            /// <summary>Runs an action on the UI thread.</summary>
            public void Post(Action action)
            {
                lock (_actions) _actions.Enqueue(action);
                PostMessage(Handle, WmRun, IntPtr.Zero, IntPtr.Zero);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WmDeviceChange) Post(_changed);
                else if (m.Msg == WmRun)
                {
                    Action action = null;
                    lock (_actions) if (_actions.Count > 0) action = _actions.Dequeue();
                    action?.Invoke();
                }
            }

            [DllImport("user32.dll")]
            private static extern bool PostMessage(IntPtr window, int message, IntPtr w, IntPtr l);
        }
    }
}
