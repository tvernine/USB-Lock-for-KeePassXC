using System.Windows.Forms;
using Microsoft.Win32;

namespace UsbLock
{
    /// <summary>Start at sign-in, for the current user only.</summary>
    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "UsbLock";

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
                    if (value) key.SetValue(Name, "\"" + Application.ExecutablePath + "\" --background");
                    else key.DeleteValue(Name, false);
                }
            }
        }
    }
}
