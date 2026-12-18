<p align="center"><img src="assets/icon-256.png" width="96" alt="StandUp Reminder icon"></p>

<h1 align="center">StandUp Reminder</h1>

<p align="center">A tiny Windows tray app that reminds you to stand up after a set time of sitting.</p>

---

Sitting for hours is hard on your back. StandUp Reminder sits quietly next to the clock and, after the interval you choose, pops up a reminder to stand, stretch and walk around. Click **I'm standing** and the timer starts again.

## Features

- **Reminder pop-up** that stays on top of other windows until you answer it, with an optional sound
- **I'm standing** restarts the timer, and **Snooze 5 min** gives you a few more minutes
- **Any interval** from 1 to 240 minutes: type it, use − / +, or pick 30 / 45 / 60 / 90
- **Tray menu** (left- or right-click the icon): time left, restart the timer, pause for 1 hour, settings, quit
- **Smart reset:** if your PC is locked, asleep or idle for 5+ minutes, you weren't sitting, so the timer starts over
- **Starts with Windows** (you can switch it on or off in the installer and in Settings)
- Small and light: about 60 KB, around 20–40 MB of memory, and no extra runtime to install. It uses .NET Framework 4.8, which comes with Windows 10 and 11.

## Download and install

1. Go to the [**Releases**](../../releases) page and download `StandUpReminder-Setup-x.y.z.exe`.
2. Run it. You can choose the install folder. No admin rights are needed for a normal install.
3. **"Windows protected your PC"?** The app isn't code-signed (signing certificates cost money), so SmartScreen warns about it. Click **More info → Run anyway**.

After installing, the app appears in the tray next to the clock. On Windows 11 it may be hidden behind the **^** arrow. You can drag it onto the taskbar to keep it visible.

**Uninstall:** Settings → Apps → Installed apps → StandUp Reminder → Uninstall.

Your settings are stored in `%APPDATA%\StandUpReminder\settings.json`.

## Build from source

Requirements: Windows 10/11, [.NET SDK 8+](https://dotnet.microsoft.com/download) and [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
winget install Microsoft.DotNet.SDK.8
winget install JRSoftware.InnoSetup

powershell -ExecutionPolicy Bypass -File build.ps1 -Version 1.0.0
```

This produces `dist\StandUpReminder-Setup-1.0.0.exe`.

**Test mode:** run `StandUpReminder.exe --fast` to make every "minute" one second, so a 45-minute reminder appears after 45 seconds. In test mode the idle check is turned off.

### Project layout

```
src/StandUpReminder/     the app (C# WinForms, .NET Framework 4.8)
  TrayAppContext.cs      tray icon, menu and the sitting timer
  ReminderForm.cs        the "Time to stand up" pop-up
  SettingsForm.cs        the settings window
  StartupManager.cs      start with Windows (HKCU Run key)
installer/               Inno Setup script
assets/                  icons (made by tools/make-icons.ps1)
build.ps1                builds the exe and the installer
```

### Publishing a release

Push a tag such as `v2.0.0`. The GitHub Action in `.github/workflows/release.yml` builds the installer and attaches it to a GitHub release:

```bash
git tag v2.0.0
git push origin v2.0.0
```

## License

[MIT](LICENSE)

> This app is a reminder tool, not medical advice. Follow your doctor's guidance for your back.
