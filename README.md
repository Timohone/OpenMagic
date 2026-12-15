# OpenMagic

Free, open-source companion app for **Apple Magic Keyboard and Magic Trackpad on Windows 10/11** (ARM64, x64, x86).
A free alternative to Magic Utilities. MIT licensed, no network access, no telemetry.

## Features

| Feature | Status |
|---|---|
| Cmd = Ctrl and macOS-style shortcuts (Cmd+Tab, Cmd+Q, Cmd+Space, Cmd+arrows, Cmd+Backspace, Option+arrows/backspace) | ✅ |
| Screenshots: Cmd+Shift+3 full screen (Pictures\Screenshots), Cmd+Shift+4 / 5 area snip (Snipping Tool) | ✅ |
| Cmd+M / Cmd+H minimize, Cmd+Ctrl+Q lock, Cmd+Ctrl+F full screen (F11), Cmd+Option+Esc Task Manager | ✅ |
| Windows key order (swap Cmd/Option) | ✅ |
| Physical layouts: ANSI, ISO (DE, CH, FR, UK, ...), JIS. Language layouts come from Windows itself | ✅ |
| Trackpad options: natural scrolling, tap to click, two-finger right click, tap and drag, pinch zoom, corner right click | ✅ |
| Trackpad click feel: Silent, Light, Medium, Firm, Off (via the driver, asks for admin rights once per change; reconnect the trackpad if it stops clicking afterwards) | ✅ |
| Start with Windows, tray icon, per-user settings | ✅ |
| Wired USB and Bluetooth | ✅ (via the trackpad driver below; keyboard is a standard HID device) |
| High DPI (PerMonitorV2) | ✅ |
| Trackpad battery level and low-battery alert (via the driver) | ✅ |
| F3–F6 as Task view, Search, Voice typing (Win+H), Notifications | ✅ (toggle in settings) |
| F7–F12 as media keys (previous, play, next, mute, volume) and F1/F2 monitor brightness via DDC/CI | ✅ (toggle in settings; Fn is not visible to Windows over USB) |
| Option key characters: German (CH/DE) | ✅ |
| Option key characters: French, Spanish, Italian (incl. French @ # key and Italian Option+à = #) | ✅ (not yet verified on French, Spanish or Italian hardware) |
| Three-finger window drag | ❌ not planned (swipe gestures come from the driver) |
| Keyboard battery level and low-battery alert | ✅ over Bluetooth. Over USB, Windows cannot load the battery interface of the keyboard (Code 10), so it shows "Not available" |
| Code signing | ❌ releases are unsigned; verify with the attestation instead, SmartScreen may warn |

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
