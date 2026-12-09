<p align="center">
  <img src="Assets/MatrixScreensaver_Icon.png"
       width="128" alt="Matrix Rain Icon">
</p>

<h1 align="center">Matrix Rain Screensaver</h1>

<p align="center">
  A native, GPU-accelerated Matrix digital rain
  screensaver for Windows, written in VB.NET and OpenGL.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/License-MIT-green">
  <img src="https://img.shields.io/badge/Platform-Windows-0078D4">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4">
  <img src="https://img.shields.io/badge/Rendering-OpenGL-5586A4">
</p>

<p align="center">
  <img src="Assets/Preview.webp"
       width="800" alt="Matrix Rain Screensaver Preview">
</p>

A native VB.NET / Windows Forms / WGL (OpenGL) port of [Rezmason's Matrix digital rain](https://github.com/Rezmason/matrix), adapted into a configurable Windows screensaver by **ill1ogik**.

The screensaver preserves the original glyph atlas, green color palette, and GPU shader-based rendering pipeline without requiring a browser, WebView, or external NuGet packages.

## Features

- **Native GPU rendering:** OpenGL-based digital rain with animated glyphs, configurable trails, color gradients, and a five-level bloom pipeline.
- **Multi-monitor support:** Configurable multi-monitor coverage.
- **Customizable exit behavior:** Double-click anywhere (default), mouse movement beyond a configurable threshold, or any keypress. Only the selected input method triggers an exit; Windows may still terminate the screensaver independently.
- **Live settings preview:** An animated OpenGL preview above the settings tabs reflects unsaved visual and performance changes in real time.

## Configuration

The settings dialog provides five tabs:

| Tab | Configurable settings |
| --- | --- |
| **Rain** | Grid columns and rows, glyph count, fall speed, rain spacing / trail length, glyph cycling speed, and glyph weight. |
| **Appearance** | Original or custom rain color, leading-glyph color and intensity, brightness, noise / dithering, bloom threshold, and bloom strength. |
| **Performance** | Bloom resolution, internal render resolution, target FPS, and vertical synchronization (VSync). |
| **Behavior** | Multiple-monitor coverage, exit method, and mouse movement threshold. |

### Live preview

The preview uses the same native OpenGL renderer as fullscreen mode. Visual changes are applied on the next rendered frame without saving the configuration.

Grid dimensions and glyph count changes reset glyph state. Changes to bloom or render resolution resize the corresponding render targets. FPS and VSync settings are applied as supported by the graphics driver. Behavior settings apply to fullscreen mode only.

The Windows Screensaver Control Panel preview uses a dedicated native Win32 child window, a private WGL device context, and the host window's DPI context. It automatically matches the preview area's size, does not take focus on click, reloads valid saved settings approximately once per second while visible, and terminates when the host window is destroyed. Neither embedded preview uses the fullscreen exit triggers.

## Requirements

- Windows 10 /11.
- .NET 8 SDK for building; Visual Studio is optional.
- A graphics driver supporting the OpenGL rendering pipeline.

No external NuGet packages or browser dependencies are required.

## Build

Open `MatrixRainVB.sln` in Visual Studio, or run the included build script from the project directory:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build-Screensaver.ps1
```

The script publishes a self-contained x64 executable and copies it to:

```text
publish\MatrixRain.scr
```

## Installation

1. Right-click `MatrixRain.scr` and select **Install** (under **Show more options** if necessary).
2. Alternatively, copy the file to `C:\Windows\System32` with administrator permission.
3. Open Windows Screen Saver Settings and select **MatrixRain**.
4. Click **Settings** to configure the screensaver, or **Preview** to test fullscreen mode.
5. Click **Apply** or **OK**.

To open the standard Windows Screen Saver Settings dialog directly, run:

```cmd
control desk.cpl,,@screensaver
```

Windows manages the idle timeout and resume authentication independently.

## Command-line arguments

| Argument | Description |
| --- | --- |
| None | Launch fullscreen (default). |
| `/s` | Launch fullscreen screensaver. |
| `/c` | Open the configuration dialog. |
| `/c:HWND` | Open configuration with the specified owner window. |
| `/p HWND` or `/p:HWND` | Render inside the supplied Windows preview window. |

For example, to open the configuration dialog directly:

```powershell
.\publish\MatrixRain.scr /c
```

## Configuration and diagnostics

Files are stored in `%LOCALAPPDATA%\MatrixRainVB\`.

| File | Purpose |
| --- | --- |
| `settings.json` | Persistent screensaver configuration. |
| `error.log` | General rendering and fullscreen errors. |
| `preview-error.log` | Windows Control Panel preview errors. |

Existing configuration files are supported. If `ExitMode` is absent, double-click is used by default. The original green swatch is normalized whenever custom tinting is disabled.

If the Windows miniature monitor remains blank, check `preview-error.log` and ensure that the installed `.scr` is the newly built version.

## Implementation notes

- The five-level bloom pipeline and glyph atlas layout remain fixed implementation details.
- Target FPS is not guaranteed and depends on hardware, rendering settings, and driver support.
- `Preview.png` is a reference image from the original port's renderer, not a screenshot of the current settings dialog.
- The source package includes previous VB.NET compilation fixes. The current combined revision has not been independently compiled or fully runtime-tested on Windows in the Linux authoring environment; preview embedding, monitor handling, and installation should be verified on the target system.

## Credits and license

**Creator of the Windows screensaver port:** ill1ogik

**Original project:** [Rezmason/matrix](https://github.com/Rezmason/matrix)  
**Original creator:** Rezmason  
**Original copyright:** Copyright (c) 2018 Rezmason

This project is distributed under the [MIT License](https://github.com/Rezmason/matrix/blob/master/LICENSE). The original copyright notice and license are preserved in `LICENSE.txt`.
