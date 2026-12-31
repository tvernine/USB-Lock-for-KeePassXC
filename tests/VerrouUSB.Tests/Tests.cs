using System;
using System.IO;
using Xunit;

namespace VerrouUSB.Tests
{
    public class KeyWatcherTests
    {
        private static readonly string[] Chosen = { "AAAA0001", "BBBB0002" };
        private static readonly string[] None = { };

        [Fact]
        public void AbsentAuDemarrage_NeVerrouillePas()
        {
            var w = new KeyWatcher();
            Assert.Empty(w.Update(Chosen, None));
            Assert.Empty(w.Update(Chosen, None));
        }

        [Fact]
        public void Retrait_VerrouilleUneSeuleFois()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, new[] { "AAAA0001" });
            Assert.Equal(new[] { "AAAA0001" }, w.Update(Chosen, None));
            Assert.Empty(w.Update(Chosen, None));
            w.Update(Chosen, new[] { "AAAA0001" });
            Assert.Single(w.Update(Chosen, None));
        }

        [Fact]
        public void AutreClefRetiree_EstIgnoree()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, new[] { "AAAA0001", "CCCC0003" });
            Assert.Empty(w.Update(Chosen, new[] { "AAAA0001" }));
        }

        [Fact]
        public void DeuxClefsBranchees_RetirerUneSuffit()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, Chosen);
            Assert.Equal(new[] { "BBBB0002" }, w.Update(Chosen, new[] { "AAAA0001" }));
        }

        [Fact]
        public void ClefDecocheePuisRetiree_NeVerrouillePas()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, new[] { "AAAA0001" });
            Assert.Empty(w.Update(new[] { "BBBB0002" }, None));
        }
    }

    public class WindowTitleTests
    {
        [Theory]
        [InlineData("base.kdbx [verrouillée] - KeePassXC", DatabaseState.Locked)]
        [InlineData("base [Locked] - KeePassXC", DatabaseState.Locked)]
        [InlineData("base - KeePassXC", DatabaseState.Unlocked)]
        [InlineData("base* - KeePassXC", DatabaseState.Unlocked)]
        [InlineData("base [gesperrt] - KeePassXC", DatabaseState.Unknown)]
        [InlineData("Paramètres - KeePassXC", DatabaseState.Unknown)]
        [InlineData("KeePassXC", DatabaseState.Unknown)]
        [InlineData("Autre appli", DatabaseState.Unknown)]
        [InlineData(null, DatabaseState.Unknown)]
        public void LitLeTitre(string title, DatabaseState expected) => Assert.Equal(expected, WindowTitle.Read(title));
    }

    public class SettingsTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        private string File1 => Path.Combine(_dir, "sous-dossier", "reglages.json");

        public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Fact]
        public void SansFichier_ValeursParDefaut()
        {
            var s = Settings.Load(File1);
            Assert.Empty(s.Keys);
            Assert.True(s.Notify);
        }

        [Fact]
        public void EnregistrerDeuxFois_PuisRelire()
        {
            var s = new Settings { KeePassXCPath = @"C:\é\KeePassXC.exe", Notify = false };
            s.Save(File1);
            s.Keys.Add(new UsbKey { Serial = "AAAA0001", Label = "Clé" });
            s.Save(File1);
            var r = Settings.Load(File1);
            Assert.Equal("Clé", Assert.Single(r.Keys).Label);
            Assert.Equal(s.KeePassXCPath, r.KeePassXCPath);
            Assert.False(r.Notify);
        }

        [Fact]
        public void ChampsManquants_NePlantePas()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File1));
            File.WriteAllText(File1, "{\"keys\":[{\"label\":\"x\"}]}");
            var s = Settings.Load(File1);
            Assert.Empty(s.Keys);
            Assert.Equal("", s.KeePassXCPath);
        }
    }
}
