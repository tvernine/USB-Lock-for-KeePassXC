using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace UsbLock
{
    public enum LockResult
    {
        Locked,        // Was open, is now locked.
        AlreadyLocked,
        StillOpen,     // Got the command but is still open.
        Sent,          // Got the command, state unknown.
        NotRunning, NotFound, Failed
    }

    public static class KeePassXC
    {
        /// <summary>Sends "KeePassXC.exe --lock" to the running instance. Call it off the UI thread.</summary>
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

        /// <summary>The command is always sent, even if the visible tab is locked: another tab may be open.</summary>
        private static LockResult Confirm(DatabaseState before)
        {
            if (before == DatabaseState.Locked) return LockResult.AlreadyLocked;
            // Locking can take a moment because KeePassXC saves the database first.
            var state = State();
            for (var i = 0; i < 20 && state != DatabaseState.Locked; i++)
            {
                Thread.Sleep(200);
                state = State();
            }
            if (state == DatabaseState.Locked) return LockResult.Locked;
            return state == DatabaseState.Unlocked ? LockResult.StillOpen : LockResult.Sent;
        }

        /// <summary>State of the visible database, read from the window title, even when minimised to the tray.</summary>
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

        /// <summary>Order: chosen path, running instance, usual install folders.</summary>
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
                    // The process has exited, or runs with different rights.
                    catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception) { }
                }
            return found;
        }

        /// <summary>
        /// With "single instance" turned off, KeePassXC ignores --lock but still reports success.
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
