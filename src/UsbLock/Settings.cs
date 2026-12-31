using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace UsbLock
{
    [DataContract]
    public sealed class UsbKey
    {
        /// <summary>Volume serial number in hexadecimal. Does not depend on the drive letter.</summary>
        [DataMember(Name = "serial")] public string Serial { get; set; }
        [DataMember(Name = "label")] public string Label { get; set; }
    }

    [DataContract]
    public sealed class Settings
    {
        [DataMember(Name = "keys")] public List<UsbKey> Keys { get; set; } = new List<UsbKey>();
        /// <summary>Empty: detect automatically.</summary>
        [DataMember(Name = "keepassxc")] public string KeePassXCPath { get; set; } = "";
        [DataMember(Name = "notify")] public bool Notify { get; set; } = true;

        public static string DefaultPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UsbLock", "settings.json");

        /// <summary>A missing file gives the defaults; an unreadable file throws.</summary>
        public static Settings Load(string path)
        {
            if (!File.Exists(path)) return new Settings();
            using (var stream = File.OpenRead(path))
            {
                var s = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream)
                        ?? throw new SerializationException("Empty file.");
                s.Keys = s.Keys ?? new List<UsbKey>();
                s.Keys.RemoveAll(k => k == null || string.IsNullOrEmpty(k.Serial));
                s.KeePassXCPath = s.KeePassXCPath ?? "";
                return s;
            }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            using (var stream = File.Create(temp))
                new DataContractJsonSerializer(typeof(Settings)).WriteObject(stream, this);
            // Atomic replace: a crash never leaves half-written settings.
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
