using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace VerrouUSB
{
    internal static class Program
    {
        public const string AppName = "Verrou USB pour KeePassXC";
        private const string Id = @"Local\VerrouUSB-6b0c1f0e";

        [STAThread]
        private static void Main(string[] args)
        {
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-reglages"))
            using (var quit = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-quitter"))
            using (var mutex = new Mutex(true, Id, out var first))
            {
                if (args.Contains("--quitter"))
                {
                    // Utilisé par l'installateur : attend que l'instance ouverte soit fermée.
                    if (!first)
                    {
                        quit.Set();
                        try { mutex.WaitOne(10000); } catch (AbandonedMutexException) { }
                    }
                    return;
                }
                if (!first)
                {
                    // Déjà lancée : relancer l'exe ouvre simplement les réglages.
                    show.Set();
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var app = new TrayApp(show, quit, !args.Contains("--arriere-plan")))
                    Application.Run(app);
                mutex.ReleaseMutex();
            }
        }
    }
}
