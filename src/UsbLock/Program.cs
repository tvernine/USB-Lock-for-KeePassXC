using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace UsbLock
{
    internal static class Program
    {
        public const string AppName = "USB Lock for KeePassXC";
        private const string Id = @"Local\UsbLock-6b0c1f0e";

        [STAThread]
        private static void Main(string[] args)
        {
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-settings"))
            using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-quit"))
            using (var mutex = new Mutex(true, Id, out var first))
            {
                if (args.Contains("--quit"))
                {
                    // Used by the installer: waits until the running instance has closed.
                    if (!first)
                    {
                        quit.Set();
                        try { mutex.WaitOne(10000); } catch (AbandonedMutexException) { }
                    }
                    return;
                }
                if (!first)
                {
                    // Already running: starting the exe again just opens the settings.
                    show.Set();
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var app = new TrayApp(show, quit, !args.Contains("--background")))
                    Application.Run(app);
                mutex.ReleaseMutex();
            }
        }
    }
}
