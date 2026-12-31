using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace VerrouUSB
{
    public enum LockResult { Sent, NotRunning, NotFound, Failed }

    public static class KeePassXC
    {
        /// <summary>Envoie « KeePassXC.exe --lock » à l'instance ouverte. À appeler hors du fil de l'interface.</summary>
        public static LockResult Lock(string configuredPath)
        {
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
                            if (p.ExitCode == 0) return LockResult.Sent;
                        }
                        else p.Kill();
                    }
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }
            }
            return LockResult.Failed;
        }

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
