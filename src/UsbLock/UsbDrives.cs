using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace UsbLock
{
    public sealed class UsbDrive
    {
        /// <summary>Null for a YubiKey, which is not a drive.</summary>
        public string Letter;
        public string Serial;
        public string Label;
    }

    /// <summary>Lists USB drives. Reads only the volume label and serial number, never the files.</summary>
    public static class UsbDrives
    {
        public static List<UsbDrive> List()
        {
            var result = new List<UsbDrive>();
            // Otherwise Windows may show "Insert a disk" for an empty card reader.
            SetThreadErrorMode(SemFailCriticalErrors, out var oldMode);
            try
            {
                foreach (var root in Directory.GetLogicalDrives())
                {
                    var type = GetDriveType(root);
                    // Network and CD drives are skipped. External hard drives report themselves as "fixed".
                    if (type != DriveRemovable && !(type == DriveFixed && IsUsb(root))) continue;
                    var label = new StringBuilder(261);
                    if (!GetVolumeInformation(root, label, label.Capacity, out var serial, out _, out _, null, 0)) continue;
                    if (serial == 0) continue;
                    result.Add(new UsbDrive
                    {
                        Letter = root.TrimEnd('\\'),
                        Serial = serial.ToString("X8"),
                        Label = label.ToString()
                    });
                }
            }
            finally { SetThreadErrorMode(oldMode, out _); }
            return result;
        }

        private static bool IsUsb(string root)
        {
            // Access 0: queries the bus type without read access or administrator rights.
            using (var h = CreateFile(@"\\.\" + root.TrimEnd('\\'), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (h.IsInvalid) return false;
                var query = new byte[12]; // StorageDeviceProperty, PropertyStandardQuery
                var answer = new byte[1024];
                if (!DeviceIoControl(h, IoctlStorageQueryProperty, query, query.Length, answer, answer.Length, out var n, IntPtr.Zero))
                    return false;
                return n >= 32 && BitConverter.ToInt32(answer, 28) == BusTypeUsb;
            }
        }

        private const uint DriveRemovable = 2, DriveFixed = 3, SemFailCriticalErrors = 1;
        private const uint IoctlStorageQueryProperty = 0x2D1400;
        private const int BusTypeUsb = 7;

        [DllImport("kernel32.dll")]
        private static extern bool SetThreadErrorMode(uint mode, out uint oldMode);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern uint GetDriveType(string root);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumeInformation(string root, StringBuilder label, int labelSize, out uint serial,
            out uint maxComponent, out uint flags, StringBuilder fileSystem, int fileSystemSize);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security,
            uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize,
            byte[] output, int outputSize, out int returned, IntPtr overlapped);
    }
}
