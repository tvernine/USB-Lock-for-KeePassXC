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

namespace VerrouUSB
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
            menu.Items.Add("Verrouiller maintenant", null, (s, e) => LockNow("Demande manuelle"));
            menu.Items.Add("Réglages…", null, (s, e) => ShowSettings());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quitter", null, (s, e) => Quit());

            _tray = new NotifyIcon { ContextMenuStrip = menu, Icon = _absent, Visible = true };
            _tray.DoubleClick += (s, e) => ShowSettings();

            _devices = new DeviceWindow(Check);
            // Contrôle de secours, au cas où Windows ne signale pas le retrait (sortie de veille, etc.).
            _timer = new System.Windows.Forms.Timer { Interval = 2000 };
            _timer.Tick += (s, e) => Check();
            _timer.Start();

            _showWait = ThreadPool.RegisterWaitForSingleObject(show, (o, t) => _devices.Post(ShowSettings), null, -1, false);
            _quitWait = ThreadPool.RegisterWaitForSingleObject(quit, (o, t) => _devices.Post(Quit), null, -1, true);

            Check();
            if (loadError != null)
                Balloon("Réglages illisibles : choisis à nouveau ta clé USB.", ToolTipIcon.Warning);
            if (openSettings || _settings.Keys.Count == 0) _devices.Post(ShowSettings);
        }

        private void Check()
        {
            List<UsbDrive> drives;
            try { drives = UsbDrives.List(); }
            catch (IOException) { return; } // Lecteur en cours de retrait : le contrôle suivant tranchera.

            var removed = _watcher.Update(_settings.Keys.Select(k => k.Serial), drives.Select(d => d.Serial));
            UpdateStatus();
            _form?.RefreshDrives(drives);
            if (removed.Count > 0) LockNow("Clé USB retirée");
        }

        private void UpdateStatus()
        {
            string text;
            if (_settings.Keys.Count == 0) text = "Aucune clé USB choisie";
            else if (_watcher.Present.Count == 0) text = "Clé USB non branchée";
            else text = "Clé USB branchée : surveillance active";
            if (_status.Text == text) return;
            _status.Text = text;
            _tray.Text = "Verrou USB\n" + text; // 63 caractères au plus
            _tray.Icon = _watcher.Present.Count > 0 ? _present : _absent;
        }

        private static string StateText()
        {
            if (!KeePassXC.IsRunning(out _)) return "KeePassXC n'est pas lancé";
            switch (KeePassXC.State())
            {
                case DatabaseState.Locked: return "KeePassXC est verrouillé";
                case DatabaseState.Unlocked: return "KeePassXC est déverrouillé";
                default: return "État de KeePassXC inconnu";
            }
        }

        private async void LockNow(string reason)
        {
            var path = _settings.KeePassXCPath;
            var result = await Task.Run(() => KeePassXC.Lock(path));
            switch (result)
            {
                case LockResult.Locked:
                    if (_settings.Notify) Balloon(reason + " : KeePassXC est verrouillé.", ToolTipIcon.Info);
                    break;
                case LockResult.AlreadyLocked:
                    break; // Rien n'a changé, pas de message.
                case LockResult.StillOpen:
                case LockResult.Sent when KeePassXC.SingleInstanceDisabled():
                    Balloon(KeePassXC.SingleInstanceDisabled()
                        ? "KeePassXC n'a sans doute pas été verrouillé : active « instance unique » dans ses paramètres généraux."
                        : reason + ", mais KeePassXC est encore ouvert. Une fiche est peut-être en cours de modification.", ToolTipIcon.Warning);
                    break;
                case LockResult.Sent:
                    if (_settings.Notify) Balloon(reason + " : KeePassXC a reçu l'ordre de se verrouiller.", ToolTipIcon.Info);
                    break;
                case LockResult.NotFound:
                    Balloon(reason + ", mais KeePassXC.exe est introuvable. Indique son emplacement dans les réglages.", ToolTipIcon.Error);
                    break;
                case LockResult.Failed:
                    Balloon(reason + ", mais KeePassXC n'a pas pu être verrouillé. Verrouille-le à la main.", ToolTipIcon.Error);
                    break;
                case LockResult.NotRunning:
                    break; // Rien d'ouvert, rien à verrouiller.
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
            using (_form = new SettingsForm(_settings, UsbDrives.List()))
            {
                _form.Icon = _present;
                if (_form.ShowDialog() == DialogResult.OK)
                {
                    _settings = _form.Result;
                    Balloon("Réglages enregistrés. L'appli reste près de l'horloge.", ToolTipIcon.Info);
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

        /// <summary>Dessine un cadenas de la couleur voulue.</summary>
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
                return Icon.FromHandle(bmp.GetHicon()); // Deux icônes, gardées jusqu'à la fermeture.
            }
        }

        /// <summary>Fenêtre invisible qui reçoit les branchements et retraits signalés par Windows.</summary>
        private sealed class DeviceWindow : NativeWindow
        {
            private const int WmDeviceChange = 0x219, WmRun = 0x8001;
            private readonly Action _changed;
            private readonly Queue<Action> _actions = new Queue<Action>();

            public DeviceWindow(Action changed)
            {
                _changed = changed;
                CreateHandle(new CreateParams { Caption = "VerrouUSB" });
            }

            /// <summary>Exécute une action sur le fil de l'interface.</summary>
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
