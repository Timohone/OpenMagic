# OpenMagic

Free, open-source companion app for **Apple Magic Keyboard and Magic Trackpad on Windows 10/11** (ARM64, x64, x86).
A free alternative to Magic Utilities. MIT licensed, no network access, no telemetry.

## Features

| Feature | Status |
|---|---|
| Cmd = Ctrl, Ctrl = Win, macOS-style shortcuts (Cmd+Tab, Cmd+Q, Cmd+Space, Cmd+arrows, Option+arrows/backspace) | ✅ |
| Windows key order (swap Cmd/Option) | ✅ |
| Physical layouts: ANSI, ISO (DE, CH, FR, UK, ...), JIS. Language layouts come from Windows itself | ✅ |
| Trackpad options: natural scrolling, tap to click, two-finger right click, tap and drag, pinch zoom, corner right click | ✅ |
| Start with Windows, tray icon, per-user settings | ✅ |
| Wired USB and Bluetooth | ✅ (via the trackpad driver below; keyboard is a standard HID device) |
| High DPI (PerMonitorV2) | ✅ |
| Battery level and low-battery alerts | 🚧 planned |
| Fn row (brightness, media, volume) | 🚧 planned, depends on the keyboard model |
| Three-finger drag, haptic strength | 🚧 planned (haptics are available in the driver's control panel) |

## Requirements

Trackpad gestures need a Precision Touchpad driver. Install the Microsoft-signed, open-source
[MagicTrackpad2ForWindows](https://github.com/vitoplantamura/MagicTrackpad2ForWindows) driver
(GPL-2.0, separate project; OpenMagic contains none of its code). Uninstall Magic Utilities first.

## Install

Download the zip for your architecture from [Releases](../../releases), then verify it:

```powershell
gh attestation verify OpenMagic-win-arm64.zip --repo Timohone/OpenMagic
```

Requires the .NET 10 Desktop Runtime. Run `OpenMagic.exe`; it lives in the system tray.

## Build

```powershell
dotnet test -c Release
dotnet publish src/OpenMagic -c Release -r win-arm64
```

## Security

See [SECURITY.md](SECURITY.md). Not affiliated with Apple or Magic Utilities.
