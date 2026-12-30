# Timbro for Windows

The Windows version, in beta. It needs Windows 11.

**What has been tested:** GitHub's Windows machine (Windows Server 2025, one display at 100%) builds it on every change. There, a folder is dragged from the desktop onto the window. Two folders and two shortcuts are stamped, get new colours from Tavolozza's file, and are restored. Each time the test asks Windows for the icon and looks at the desktop. After the undo, the `desktop.ini`, the shortcuts, their dates and marks and the icons are the same as before, byte for byte. A new wallpaper changes the colours, and a folder of Windows is refused.

**What hasn't:** nobody has used it on a real PC. Windows 11 itself, scaling above 100%, several displays, OneDrive folders, network drives, USB sticks and the Arm build are untested. The test sees the icon of a Start menu shortcut through Windows, but doesn't open the Start menu. The windows for choosing files, the menus and *Open when I sign in* are untested too. So are Windows' own folders with a special icon, such as Downloads: File Explorer may keep its own icon for them in the list at the left.

## Install

1. Download [x64 or Arm64](https://github.com/orlifera/timbro/releases), from the newest release named *Timbro for Windows*, and unzip it where you want to keep it.
2. Open `Timbro.exe`. It isn't signed, so Windows may warn: **More info**, then **Run anyway**.
3. Drop folders and shortcuts on the window. When you close it, Timbro stays next to the clock, perhaps behind the **^**.

To remove it, click **Restore all** first. Then switch off *Open when I sign in*, quit it, and delete its folder and `%APPDATA%\Timbro`. If you delete that folder while shortcuts are stamped, they lose their icon.

## How it differs from the Mac app

| Mac | Windows |
|---|---|
| Changes the icon of an app | Program files can't be changed, so it changes shortcuts: on your desktop, in your part of the Start menu, or in a folder of yours |
| Apps from macOS can't be changed | Shortcuts for everyone who uses the PC need an administrator, so they are left out, and Timbro says so. Many programs install theirs that way |
| Always dark | Light or dark, as Windows is set. Both come from the same theme |
| SF Symbols | 22 symbols from Windows' own symbol font, and two drawn for Timbro. The hammer is a wrench |
| Open at login | Open when I sign in |

If *Open when I sign in* is on, opening `Timbro.exe` shows only the icon next to the clock. Click it, or open the program once more, for the window.

At 16 pixels, as in lists, the finer symbols such as the graduation cap are hard to tell apart.

An icon pinned to the taskbar may stay the old one, because Windows keeps a shortcut of its own there. Shortcuts to web pages and Steam games (`.url`) are not supported.

## What it does to a folder

It writes the icon into `desktop.ini`, the file Windows has for this. The icon is in the folder too, hidden, with a name like `timbro-0123456789ab.ico`. The folder gets the read-only mark, which tells Windows to look into `desktop.ini`. It doesn't stop you from changing what is in the folder.

- **Everything else in an existing `desktop.ini` stays.** Timbro keeps the original with its dates and marks, and *Restore* brings it back exactly. If somebody else has changed the file since, only the icon goes back.
- **If you move the folder on this PC,** the icon goes along, but Timbro no longer finds it. Restore it before you move it, or add it again and choose *Stamp*, then *Restore*: that brings back the normal folder, not an icon of your own from before.
- **If you move the folder to another PC,** the icon goes along on a drive that keeps the marks of files. A zip file, a cloud folder, Git or a download may drop them, and then Windows shows a normal folder. Windows may also ignore a `desktop.ini` that came from the internet or a network. To take the icon off by hand, delete `desktop.ini` and the `timbro-….ico` file. They are hidden: in File Explorer, choose to see hidden and protected system files first.

Timbro refuses whole drives, the folders of Windows and of programs, `AppData`, and your user folder itself.

## What it does to a shortcut

It changes where the shortcut finds its icon, and nothing else. The new icon is in `%APPDATA%\Timbro\Icons`. The original shortcut is kept, and *Restore* brings it back exactly.

The list and the originals are in `%APPDATA%\Timbro\state.json`, and problems are written to `log.txt` next to it. No network, no account.

## Colours

They come from `%APPDATA%\Tavolozza\palette.json` if [Tavolozza](https://github.com/orlifera/tavolozza) is in use, and from the wallpaper of the main display otherwise. With *Keep up with the colours* on, what is stamped follows, as long as Timbro is running.

## Build it

Needs the .NET 10 SDK, on Windows, macOS or Linux.

    dotnet test windows/tests/Core.Tests
    scripts/build-windows.sh            # or: scripts/build-windows.sh win-arm64

`windows/src/Core` has the logic, `windows/src/App` the app, and `windows/src/Kit` what it shares with my other apps for Windows. `windows/tests/live/live.ps1` is the test on a real desktop. A tag like `windows-v0.1.0` makes a pre-release.

`TIMBRO_DATA=C:\some\folder` runs it with other settings than your own. That copy can only change icons inside that folder, or in the ones that `TIMBRO_ONLY` names, with `;` between them.

What cost time: Explorer remembers icons by file name, so every new icon gets a new name. It also remembers `desktop.ini`. Writing the file and sending `SHCNE_UPDATEITEM` was not enough, and the desktop kept the old icon now and then. Setting the icon with `SHGetSetFolderCustomSettings` as well, and sending `SHUpdateImage` for the old one, works on the test machine. The undo needs the same call first, while Timbro's icon is still there, and then the original file goes over it. That call also puts the read-only mark in the place of a folder's system mark, so both are saved.
