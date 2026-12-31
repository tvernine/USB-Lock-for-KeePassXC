using System;
using System.IO;
using Xunit;

namespace UsbLock.Tests
{
    public class KeyWatcherTests
    {
        private static readonly string[] Chosen = { "AAAA0001", "BBBB0002" };
        private static readonly string[] None = { };

        [Fact]
        public void AbsentAtStartup_DoesNotLock()
        {
            var w = new KeyWatcher();
            Assert.Empty(w.Update(Chosen, None));
            Assert.Empty(w.Update(Chosen, None));
        }

        [Fact]
        public void Removal_LocksOnlyOnce()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, new[] { "AAAA0001" });
            Assert.Equal(new[] { "AAAA0001" }, w.Update(Chosen, None));
            Assert.Empty(w.Update(Chosen, None));
            w.Update(Chosen, new[] { "AAAA0001" });
            Assert.Single(w.Update(Chosen, None));
        }

        [Fact]
        public void OtherKeyRemoved_IsIgnored()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, new[] { "AAAA0001", "CCCC0003" });
            Assert.Empty(w.Update(Chosen, new[] { "AAAA0001" }));
        }

        [Fact]
        public void TwoKeysPluggedIn_RemovingOneIsEnough()
        {
            var w = new KeyWatcher();
            w.Update(Chosen, Chosen);
            Assert.Equal(new[] { "BBBB0002" }, w.Update(Chosen, new[] { "AAAA0001" }));
        }

        [Fact]
        public void KeyUntickedThenRemoved_DoesNotLock()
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
        [InlineData("Another app", DatabaseState.Unknown)]
        [InlineData(null, DatabaseState.Unknown)]
        public void ReadsTitle(string title, DatabaseState expected) => Assert.Equal(expected, WindowTitle.Read(title));
    }

    public class YubiKeyIdTests
    {
        [Theory]
        [InlineData(@"USB\VID_1050&PID_0407\5&2C2B2F0&0&3", true)]
        [InlineData(@"usb\vid_1050&pid_0010\0001234567", true)]
        [InlineData(@"USB\VID_1050&PID_0407&MI_00\6&1A2B3C&0&0000", true)]
        [InlineData(@"USB\VID_1050&PID_0030\0001", false)] // YubiHSM
        [InlineData(@"USB\VID_0781&PID_5581\4C530001", false)]
        [InlineData(@"HID\VID_1050&PID_0407\7&1", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void RecognisesYubiKeys(string id, bool expected) => Assert.Equal(expected, YubiKeyId.Matches(id));
    }

    public class SettingsTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        private string File1 => Path.Combine(_dir, "subfolder", "settings.json");

        public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        [Fact]
        public void NoFile_GivesDefaults()
        {
            var s = Settings.Load(File1);
            Assert.Empty(s.Keys);
            Assert.True(s.Notify);
        }

        [Fact]
        public void SaveTwice_ThenLoad()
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
        public void MissingFields_DoNotCrash()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File1));
            File.WriteAllText(File1, "{\"keys\":[{\"label\":\"x\"}]}");
            var s = Settings.Load(File1);
            Assert.Empty(s.Keys);
            Assert.Equal("", s.KeePassXCPath);
        }
    }
}
