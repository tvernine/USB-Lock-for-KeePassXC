# USB Lock for KeePassXC

[![Downloads](https://img.shields.io/github/downloads/tvernine/USB-Lock-for-KeePassXC/total)](https://github.com/tvernine/USB-Lock-for-KeePassXC/releases)

A small Windows app that locks [KeePassXC](https://keepassxc.org) as soon as you remove the USB key or YubiKey you chose.

This is an unofficial project. It is not affiliated with the KeePassXC team.

![Settings window: a list of USB keys to tick, the location of KeePassXC.exe and two options](docs/settings.png)

## Install

1. Download the latest installer from the [Releases page](https://github.com/tvernine/USB-Lock-for-KeePassXC/releases) and run it. It installs for your account only and needs no administrator rights.
2. Pick your language: English or French.
3. Plug in your USB key or YubiKey, tick it in the list and click **Save**.

The app then stays next to the clock. The padlock is green when your key is plugged in and grey when it is not.

To change the USB key, start the app again from the Start menu. To change the language, run the installer again.

The installer is not signed, so Windows may show a warning the first time you run it.

Requires Windows 10 or 11 with .NET Framework 4.8.
USB keys are tested on a real Windows PC with KeePassXC.

## How it works

- Your USB key is recognised by its volume serial number, even if its drive letter changes. If you format the key, you have to choose it again.
- A YubiKey is recognised by its USB device ID. The app never opens it or talks to it.
- When a ticked key is removed, the app runs `KeePassXC.exe --lock`. If several ticked keys are plugged in, removing any one of them locks KeePassXC.
- The app then reads the KeePassXC window title to check that it is locked. It stays silent if KeePassXC was already locked, and warns you if it is still open.
- The app never opens the files on your USB key and does not use the network.
- Settings are stored in `%APPDATA%\UsbLock\settings.json`.

## Limitations

- **YubiKey support is new:** it has only been tested with a simulated YubiKey. If you own one, please [tell us how it goes](https://github.com/tvernine/USB-Lock-for-KeePassXC/issues).
- **Several YubiKeys:** Windows does not tell them apart, so any YubiKey counts. With two plugged in, KeePassXC locks when the last one is removed. A YubiKey used over NFC is not detected.
- **Unsaved changes with a YubiKey:** KeePassXC needs the key to save, so it stays open until you plug it back in. The app warns you.
- **Entry being edited:** KeePassXC asks whether to discard your changes, and stays open until you answer.
- **Lock state:** it is only recognised when KeePassXC is in English or French, and only for the visible tab. In other languages, the app just says that the lock command was sent.
- **Single instance:** this KeePassXC option must stay on (it is by default), otherwise `--lock` does nothing.
- **Quick unlock (Windows Hello):** if it is on, the database can be reopened without the USB key.
- The app locks KeePassXC. It does not replace a key file or a password, and a volume serial number can be copied.
- If the app is not running, removing the key does not lock anything.

## Build

With the .NET 8 SDK and NSIS, on Linux or Windows:

```
dotnet test tests/UsbLock.Tests
dotnet build -c Release src/UsbLock
mkdir dist
makensis -DVERSION=0.4.0 installer/installer.nsi
```

`tests/FakeKeePassXC` is a fake KeePassXC that logs the commands it receives, so you can try the app without touching a real database.

## License

MIT, see [LICENSE](LICENSE).

## AI

Built with the help of Claude Opus 5.6
