using System;
using System.Globalization;
using Microsoft.Win32;

namespace UsbLock
{
    /// <summary>The installer stores the chosen language. Without it, the app follows Windows.</summary>
    internal static class Language
    {
        private static readonly bool French = IsFrench();

        /// <summary>Returns the text in the chosen language.</summary>
        public static string T(string english, string french) => French ? french : english;

        private static bool IsFrench()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\UsbLock"))
            {
                var chosen = key?.GetValue("Language") as string;
                if (!string.IsNullOrEmpty(chosen)) return chosen.Equals("fr", StringComparison.OrdinalIgnoreCase);
            }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
        }
    }
}
