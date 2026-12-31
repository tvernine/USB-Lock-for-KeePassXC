using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace VerrouUSB
{
    [DataContract]
    public sealed class UsbKey
    {
        /// <summary>Numéro de série du volume, en hexadécimal. Ne dépend pas de la lettre du lecteur.</summary>
        [DataMember(Name = "serial")] public string Serial { get; set; }
        [DataMember(Name = "label")] public string Label { get; set; }
    }

    [DataContract]
    public sealed class Settings
    {
        [DataMember(Name = "keys")] public List<UsbKey> Keys { get; set; } = new List<UsbKey>();
        /// <summary>Vide : recherche automatique.</summary>
        [DataMember(Name = "keepassxc")] public string KeePassXCPath { get; set; } = "";
        [DataMember(Name = "notify")] public bool Notify { get; set; } = true;

        public static string DefaultPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VerrouUSB", "reglages.json");

        /// <summary>Un fichier absent donne les réglages par défaut ; un fichier illisible lève une exception.</summary>
        public static Settings Load(string path)
        {
            if (!File.Exists(path)) return new Settings();
            using (var stream = File.OpenRead(path))
            {
                var s = (Settings)new DataContractJsonSerializer(typeof(Settings)).ReadObject(stream)
                        ?? throw new SerializationException("Fichier vide.");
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
            // Remplacement en une fois : une coupure ne laisse pas de réglages à moitié écrits.
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
