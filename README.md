<p align="center">
  <picture>
    <source media="(max-width: 600px) and (prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/JImmyB0nes/KeePass-DarkMode/master/docs/brand/banner-narrow-dark.svg">
    <source media="(max-width: 600px)" srcset="https://raw.githubusercontent.com/JImmyB0nes/KeePass-DarkMode/master/docs/brand/banner-narrow-light.svg">
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/JImmyB0nes/KeePass-DarkMode/master/docs/brand/banner-dark.svg">
    <img src="https://raw.githubusercontent.com/JImmyB0nes/KeePass-DarkMode/master/docs/brand/banner-light.svg" alt="KeePass DarkMode. A dark theme for KeePass 2 with custom colours and live preview. Everything else stays as it is." width="100%">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/JImmyB0nes/KeePass-DarkMode/releases/latest"><img src="https://img.shields.io/github/v/release/JImmyB0nes/KeePass-DarkMode?style=flat-square&labelColor=2b2e36&color=ff6a33&label=release" alt="Latest release"></a>
  <a href="https://github.com/JImmyB0nes/KeePass-DarkMode/releases"><img src="https://img.shields.io/github/downloads/JImmyB0nes/KeePass-DarkMode/total?style=flat-square&labelColor=2b2e36&color=ff6a33&label=downloads" alt="Release downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-ff6a33?style=flat-square&labelColor=2b2e36" alt="Windows: 10 | 11">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.5%2B-ff6a33?style=flat-square&labelColor=2b2e36&logo=dotnet&logoColor=white" alt=".NET Framework: 4.5+">
  <a href="https://git.jimmybones.de/jimmybones/KeePass-DarkMode"><img src="https://img.shields.io/badge/mirror-Forgejo-ff6a33?style=flat-square&labelColor=2b2e36&logo=forgejo&logoColor=white" alt="mirror: Forgejo"></a>
  <img src="https://komarev.com/ghpvc/?username=JImmyB0nes&repo=KeePass-DarkMode&label=views&color=ff6a33&style=flat-square" alt="README views">
</p>

<p align="center">
  <a href="#screenshots">Screenshots</a> ·
  <a href="#quick-start">Quick Start</a> ·
  <a href="#installation">Installation</a> ·
  <a href="#features">Features</a> ·
  <a href="#custom-themes">Custom Themes</a> ·
  <a href="#troubleshooting">Troubleshooting</a> ·
  <a href="#compatibility">Compatibility</a> ·
  <a href="#development">Development</a>
</p>

## Screenshots

![Main window](docs/images/main-window.png)

| Edit entry dialog | Tools menu with dark-theme toggle |
|---|---|
| ![Edit entry](docs/images/edit-entry.png) | ![Tools menu](docs/images/tools-menu.png) |

| Theme configuration with live preview | KeePass options |
|---|---|
| ![Theme options](docs/images/options-darkmode.png) | ![Options](docs/images/options-security.png) |

### Themes

| Windows 11 | Dracula |
|---|---|
| ![Windows 11 theme](docs/images/theme-win11.png) | ![Dracula theme](docs/images/theme-dracula.png) |

| Colorblind | High Contrast |
|---|---|
| ![Colorblind theme](docs/images/theme-colorblind.png) | ![High contrast theme](docs/images/theme-highcontrast.png) |

<sub>Version 1.8.16 with KeePass 2.62, rendered under Wine. Fonts, scroll bars and the title bar look different on Windows.</sub>


## Quick Start

```
CTRL + T          Toggle theme
```

Alternatively via the menu: **Tools → Dark Theme** (the menu item shows the name of the active theme)


## Installation

1. Download **[KeePassDarkMode.plgx](https://github.com/JImmyB0nes/KeePass-DarkMode/raw/master/KeePassDarkMode.plgx)** (current version, always up to date) — or pick a specific version on the [release page](https://github.com/JImmyB0nes/KeePass-DarkMode/releases)
2. Remove any older `KeePassDarkMode*.plgx` and copy the new file into the plugin folder — depending on your KeePass version:

   | Version | Path |
   |---|---|
   | KeePass standard | `C:\Program Files\KeePass Password Safe 2\Plugins\` |
   | KeePass standard (older 32-bit install) | `C:\Program Files (x86)\KeePass Password Safe 2\Plugins\` |
   | Pleasant PPS | `C:\Program Files (x86)\Pleasant Solutions\KeePass for Pleasant Password Server\Plugins\` |

3. Restart KeePass — done.

> [!TIP]
> You can open the plugin folder directly via **Tools → Plugins → Open Plugin Folder...**. KeePass only loads plugins at startup — after copying the file, a restart is required.


## Features

| | |
|---|---|
| **Dark theme** | Calm, modern color palette for the entire KeePass UI |
| **Five themes** | Default, Windows 11, Dracula, Colorblind and High Contrast — switchable from a dropdown |
| **Hotkey** | `CTRL+T` to toggle — fully configurable |
| **Theme editor** | Create your own color schemes via GUI, no editing of text files required |
| **Plgx format** | A single file installs/updates the plugin — no compiling needed |
| **Theme detection** | Follows the Windows color scheme — active in dark mode, inactive in light mode |
| **Windows accent** | Optional: links, menus and selections use the Windows accent color and follow it live |
| **Vector icons** | Toolbar and menu icons are drawn in the theme color (`ModernIcons` in the theme file) |
| **Readable by design** | Menu and selection text switches to a readable color if the contrast is too low |
| **Update notice** | Shows a new version directly in the *Tools* menu |
| **Flicker-free** | Dialogs and text boxes are built dark before their first paint |
| **Native dialogs** | Message boxes and windows get a dark title bar |


## Custom Themes

Use the built-in theme editor (**Tools → Options → KeePass-DarkMode → Open editor**) to create your own color schemes. Changing a color in the **palette** updates everything that uses it; **Preview** shows the result right away and **Save** writes an `.ini` file.

You can also simply drop your own theme file (`.ini`) into the plugin folder — it appears automatically in the selection under **Tools → Options → KeePass-DarkMode**. An empty template with all available keys is in [`themes/KeePass-DarkMode.ini`](themes/KeePass-DarkMode.ini).

Five bundled themes are included:

| Theme | Description |
|---|---|
| `DarkTheme.ini` | Classic dark theme (default) |
| `DarkThemeWin11.ini` | Matched to the Windows 11 look |
| `DarkThemeDracula.ini` | Based on the Dracula palette |
| `DarkThemeColorblind.ini` | Contrast tuned for color vision deficiency |
| `DarkThemeHighContrast.ini` | High contrast for accessible viewing |


## Troubleshooting

### Clear the plugin cache

After an update, a stale plugin cache can cause loading problems. Simply delete `%LOCALAPPDATA%\KeePass\PluginCache\` (for Pleasant PPS: `%LOCALAPPDATA%\PleasantKeePass\PluginCache\`) and restart KeePass.

### The hot key does nothing

Another plugin or KeePass itself may use the same shortcut. Choose a different one under **Tools → Options → KeePass-DarkMode → Toggle hot key**.

### Some areas stay light

KeePass uses classic Windows controls that can only be recolored to a limited extent. Individual spots (e.g. certain dialogs and system menus) may remain light — practical for daily use, but not a pixel-perfect theming.


## Compatibility

- **KeePass:** 2.4x and newer (built against 2.42, runs with current versions)
- **Windows:** 10 and 11
- **.NET Framework:** 4.5 or newer


## Development

```bash
# Build on Windows (requires .NET Framework 4.5)
msbuild KeePass-DarkMode.sln /p:Configuration=Release

# Build and create the plgx package in one step
cd build
build.cmd
```

Builds run on Windows with MSBuild (.NET Framework 4.5) — GitHub Actions are disabled; builds are produced locally or on a separate build machine.

**Important when building the plgx:** KeePass takes the `BaseFileName` from `<AssemblyName>` in the `.csproj` and derives the expected plugin class `<AssemblyName>.<AssemblyName>Ext` from it. File name, assembly name and class name must match.

**Release checklist:** version in `AssemblyInfo.cs`, changelog and version in `update.txt`, new `KeePassDarkMode.plgx` in the repository root (the README download points to it), then create the GitHub release.

---

<p align="center">
  <sub><a href="https://jimmybones.de">jimmybones.de</a> · <a href="https://github.com/JImmyB0nes">More projects by JImmyB0nes</a></sub>
</p>
