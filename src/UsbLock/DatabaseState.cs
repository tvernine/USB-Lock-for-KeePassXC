using System;
using System.Linq;

namespace UsbLock
{
    public enum DatabaseState { Unknown, Locked, Unlocked }

    /// <summary>
    /// KeePassXC exposes its state in only one place other apps can see: its window title,
    /// "database [Locked] - KeePassXC". The title only describes the visible tab.
    /// When in doubt the state is Unknown, never a wrong "Locked".
    /// </summary>
    public static class WindowTitle
    {
        private const string Suffix = " - KeePassXC";
        // KeePassXC translates its title. English and French are recognised.
        private static readonly string[] LockedMarks = { "[verrouillée]", "[Locked]" };
        // Screens that say nothing about a database being open or locked.
        private static readonly string[] OtherScreens =
            { "Paramètres", "Settings", "Générateur de mot de passe", "Générateur de mots de passe", "Password Generator" };

        public static bool IsMainWindow(string title) =>
            title == "KeePassXC" || title.EndsWith(Suffix, StringComparison.Ordinal);

        public static DatabaseState Read(string title)
        {
            if (title == null || !title.EndsWith(Suffix, StringComparison.Ordinal)) return DatabaseState.Unknown;
            var name = title.Substring(0, title.Length - Suffix.Length).TrimEnd('*');
            if (LockedMarks.Any(m => name.EndsWith(m, StringComparison.OrdinalIgnoreCase))) return DatabaseState.Locked;
            // Any other bracketed mark could be "Locked" in another language.
            if (name.Length == 0 || name.EndsWith("]") || OtherScreens.Contains(name)) return DatabaseState.Unknown;
            return DatabaseState.Unlocked;
        }
    }
}
