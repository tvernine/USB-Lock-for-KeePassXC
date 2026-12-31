using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace UsbLock
{
    /// <summary>Looks at the IDs of the USB devices plugged in. Never opens or talks to a device.</summary>
    internal static class UsbDevices
    {
        /// <exception cref="IOException">Windows could not list the devices.</exception>
        public static bool YubiKeyPresent()
        {
            var set = SetupDiGetClassDevs(IntPtr.Zero, "USB", IntPtr.Zero, DigcfPresent | DigcfAllClasses);
            if (set == InvalidHandle) throw new IOException("USB devices", new Win32Exception());
            try
            {
                var device = new DeviceInfo { Size = Marshal.SizeOf(typeof(DeviceInfo)) };
                var id = new StringBuilder(512);
                for (var i = 0; SetupDiEnumDeviceInfo(set, i, ref device); i++)
                    if (SetupDiGetDeviceInstanceId(set, ref device, id, id.Capacity, out _) && YubiKeyId.Matches(id.ToString()))
                        return true;
                return false;
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }

        private const int DigcfPresent = 2, DigcfAllClasses = 4;
        private static readonly IntPtr InvalidHandle = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInfo
        {
            public int Size;
            public Guid Class;
            public int Instance;
            public IntPtr Reserved;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr classGuid, string enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref DeviceInfo device);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDeviceInstanceId(IntPtr set, ref DeviceInfo device, StringBuilder id, int size, out int needed);
        [DllImport("setupapi.dll")]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    }
}
