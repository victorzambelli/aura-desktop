<div align="center">
  <img src="Assets/Aura.png" width="96" alt="Aura Desktop logo">

# Aura Desktop

A minimalist Windows desktop organizer with floating, translucent panels.

**Windows · C# · WPF · .NET 10**

</div>

## Features

- Create, rename, move, resize and collapse desktop categories.
- Drag and drop files, folders and shortcuts; swap items by dropping one onto another.
- Keep shortcut copies in a local library, without deleting the original files.
- Save your layout automatically.
- Dark contextual menus, custom dialogs and a system tray icon.
- Optional startup with Windows and optional hiding of native desktop icons.
- Panels are excluded from the usual Windows app switcher.

## Getting started

1. Download the Windows x64 ZIP from [Releases](../../releases).
2. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64) if needed.
3. Extract the entire ZIP to a permanent folder and launch `AuraDesktop.exe`.
4. Drag a file, folder or shortcut from File Explorer into the empty Workspace panel.
5. Use the three-dot menu to create or rename categories. Double-click items to open them.

## Languages

Aura includes English and Brazilian Portuguese in a single download.

- On first launch, Windows Portuguese language settings select Brazilian Portuguese; other languages default to English.
- Right-click the Aura tray icon and choose **Language: English** or **Idioma: Português (Brasil)**. Menus and new dialogs update without restarting.
- Existing category names and file names remain unchanged. The language preference is stored locally and restored on the next launch.

To propose another language, open an issue with suggested translations. The UI strings are centralized in [Localization.cs](Localization.cs).

## Privacy and data

Aura stores its settings and copied shortcuts locally in `%LOCALAPPDATA%\AuraDesktop`. The source does not implement telemetry, accounts or cloud synchronization. No personal layout or shortcuts are included in this repository.

Native icons remain visible on first launch. Automatic startup is opt-in through the tray menu. Ordinary files and folders are referenced, not copied. Removing an item from a panel does not delete its original file. Do not delete a shortcut's actual target.

## Build from source

Install the .NET 10 SDK on Windows.

```powershell
dotnet build AuraDesktop.csproj -c Release
Start-Process .\bin\Release\net10.0-windows\AuraDesktop.exe -ArgumentList '--self-test' -Wait -PassThru
```

The built-in tests exercise ordering, category placement, menu/dialog templates, embedded icon resources, language switching and language preference persistence.

## Notes

- This is an initial public release. Windows shell integration may vary across Windows versions, display scaling and desktop customization tools.
- Wallpaper Engine and TaskbarX have been used alongside Aura on the development machine; they are optional and not bundled.
- The portable executable is not digitally signed. There is no installer or automatic updater.
- To uninstall, disable startup in the tray menu, exit Aura and remove the extracted application folder. Local settings can be retained or manually deleted after backing them up.

## License

You can download and run the published application. A redistribution/modification license has not yet been selected. Public availability alone does not grant an open-source license. See future repository updates for licensing details.
