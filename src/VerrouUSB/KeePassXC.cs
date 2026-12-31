using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace VerrouUSB
{
    public enum LockResult
    {
        Locked,        // Était ouvert, est maintenant verrouillé.
        AlreadyLocked,
        StillOpen,     // A reçu l'ordre, mais reste ouvert.
        Sent,          // A reçu l'ordre, état inconnu.
        NotRunning, NotFound, Failed
    }

    public static class KeePassXC
    {
        /// <summary>Envoie « KeePassXC.exe --lock » à l'instance ouverte. À appeler hors du fil de l'interface.</summary>
        public static LockResult Lock(string configuredPath)
        {
            var before = State();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                if (attempt > 0) Thread.Sleep(1000);
                if (!IsRunning(out var runningPath)) return LockResult.NotRunning;
                var exe = Find(configuredPath, runningPath);
                if (exe == null) return LockResult.NotFound;
                try
                {
                    using (var p = Process.Start(new ProcessStartInfo(exe, "--lock") { UseShellExecute = false }))
                    {
                        if (p.WaitForExit(10000))
                        {
                            if (p.ExitCode == 0) return Confirm(before);
                        }
                        else p.Kill();
                    }
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }
            }
            return LockResult.Failed;
        }

        /// <summary>L'ordre part toujours, même si l'onglet affiché est déjà verrouillé : un autre peut être ouvert.</summary>
        private static LockResult Confirm(DatabaseState before)
        {
            if (before == DatabaseState.Locked) return LockResult.AlreadyLocked;
            // Verrouiller peut prendre un moment, car KeePassXC enregistre d'abord la base.
            var state = State();
            for (var i = 0; i < 20 && state != DatabaseState.Locked; i++)
            {
                Thread.Sleep(200);
                state = State();
            }
            if (state == DatabaseState.Locked) return LockResult.Locked;
            return state == DatabaseState.Unlocked ? LockResult.StillOpen : LockResult.Sent;
        }

        /// <summary>État de la base affichée, d'après le titre de la fenêtre, même réduite près de l'horloge.</summary>
        public static DatabaseState State()
        {
            var ids = new HashSet<uint>();
            int session;
            using (var me = Process.GetCurrentProcess()) session = me.SessionId;
            foreach (var p in Process.GetProcessesByName("KeePassXC"))
                using (p)
                {
                    try { if (p.SessionId == session) ids.Add((uint)p.Id); }
                    catch (InvalidOperationException) { }
                }
            if (ids.Count == 0) return DatabaseState.Unknown;

            var states = new List<DatabaseState>();
            EnumWindows((window, _) =>
            {
                GetWindowThreadProcessId(window, out var id);
                if (!ids.Contains(id)) return true;
                var title = new StringBuilder(1024);
                GetWindowText(window, title, title.Capacity);
                if (WindowTitle.IsMainWindow(title.ToString())) states.Add(WindowTitle.Read(title.ToString()));
                return true;
            }, IntPtr.Zero);
            if (states.Contains(DatabaseState.Unlocked)) return DatabaseState.Unlocked;
            return states.Count > 0 && states.All(s => s == DatabaseState.Locked) ? DatabaseState.Locked : DatabaseState.Unknown;
        }

        private delegate bool EnumWindowsCallback(IntPtr window, IntPtr parameter);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr parameter);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int size);

        /// <summary>Ordre : chemin choisi, instance ouverte, dossiers d'installation habituels.</summary>
        public static string Find(string configuredPath, string runningPath = null)
        {
            var candidates = new List<string> { configuredPath, runningPath };
            foreach (var folder in new[]
            {
                Environment.GetEnvironmentVariable("ProgramW6432"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            })
                if (!string.IsNullOrEmpty(folder)) candidates.Add(Path.Combine(folder, "KeePassXC", "KeePassXC.exe"));
            return candidates.FirstOrDefault(c => !string.IsNullOrEmpty(c) && File.Exists(c));
        }

        public static bool IsRunning(out string path)
        {
            path = null;
            var found = false;
            int session;
            using (var me = Process.GetCurrentProcess()) session = me.SessionId;
            foreach (var p in Process.GetProcessesByName("KeePassXC"))
                using (p)
                {
                    try
                    {
                        if (p.SessionId != session) continue;
                        found = true;
                        path = path ?? p.MainModule.FileName;
                    }
                    // Processus terminé entre-temps, ou lancé avec d'autres droits.
                    catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception) { }
                }
            return found;
        }

        /// <summary>
        /// Sans l'option « instance unique », KeePassXC ignore --lock tout en répondant que tout va bien.
        /// </summary>
        public static bool SingleInstanceDisabled()
        {
            try
            {
                var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeePassXC", "keepassxc.ini");
                return File.Exists(ini) && File.ReadLines(ini)
                    .Any(l => l.Replace(" ", "").Equals("SingleInstance=false", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
        }
    }
}
