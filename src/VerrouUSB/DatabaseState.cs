using System;
using System.Linq;

namespace VerrouUSB
{
    public enum DatabaseState { Unknown, Locked, Unlocked }

    /// <summary>
    /// KeePassXC n'indique son état qu'à un endroit visible de l'extérieur : le titre de sa fenêtre,
    /// « base [verrouillée] - KeePassXC ». Le titre ne parle que de l'onglet affiché.
    /// Dans le doute, l'état est inconnu : jamais « verrouillé » à tort.
    /// </summary>
    public static class WindowTitle
    {
        private const string Suffix = " - KeePassXC";
        private static readonly string[] LockedMarks = { "[verrouillée]", "[Locked]" };
        // Écrans sans rapport avec une base ouverte ou fermée.
        private static readonly string[] OtherScreens =
            { "Paramètres", "Settings", "Générateur de mot de passe", "Générateur de mots de passe", "Password Generator" };

        public static bool IsMainWindow(string title) =>
            title == "KeePassXC" || title.EndsWith(Suffix, StringComparison.Ordinal);

        public static DatabaseState Read(string title)
        {
            if (title == null || !title.EndsWith(Suffix, StringComparison.Ordinal)) return DatabaseState.Unknown;
            var name = title.Substring(0, title.Length - Suffix.Length).TrimEnd('*');
            if (LockedMarks.Any(m => name.EndsWith(m, StringComparison.OrdinalIgnoreCase))) return DatabaseState.Locked;
            // Une autre mention entre crochets peut être « verrouillée » dans une autre langue.
            if (name.Length == 0 || name.EndsWith("]") || OtherScreens.Contains(name)) return DatabaseState.Unknown;
            return DatabaseState.Unlocked;
        }
    }
}
