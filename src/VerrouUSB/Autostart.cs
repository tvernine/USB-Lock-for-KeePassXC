using System.Windows.Forms;
using Microsoft.Win32;

namespace VerrouUSB
{
    /// <summary>Lancement à l'ouverture de session, pour l'utilisateur courant seulement.</summary>
    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "VerrouUSB";

        public static bool Enabled
        {
            get
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key?.GetValue(Name) != null;
            }
            set
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(Name, "\"" + Application.ExecutablePath + "\" --arriere-plan");
                    else key.DeleteValue(Name, false);
                }
            }
        }
    }
}
