using System;

namespace UsbLock
{
    /// <summary>
    /// Recognises a YubiKey from its Windows device ID, such as "USB\VID_1050&amp;PID_0407\...".
    /// Most YubiKeys do not give Windows a serial number, so they all count as the same key.
    /// </summary>
    public static class YubiKeyId
    {
        /// <summary>Stands in for a volume serial number in the settings.</summary>
        public const string Serial = "YUBIKEY";

        private const string YubicoPrefix = @"USB\VID_1050&PID_";
        private const string YubiHsm = "0030"; // Also made by Yubico, but not a YubiKey.

        public static bool Matches(string deviceId) =>
            deviceId != null
            && deviceId.StartsWith(YubicoPrefix, StringComparison.OrdinalIgnoreCase)
            && string.CompareOrdinal(deviceId, YubicoPrefix.Length, YubiHsm, 0, YubiHsm.Length) != 0;
    }
}
