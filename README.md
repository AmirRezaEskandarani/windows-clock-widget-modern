<div align="center">

# 🕰️ Windows 10 / 11 Analog Clock Widgets

**Free, lightweight floating analog clock desktop widget for Windows 10 & Windows 11**  
A transparent, customizable desktop clock built with **HTML5 / CSS3 / SVG** and a minimal **.NET 8 + WebView2** DWM host — featuring 8 themes, multi-timezone support, and zero bloat.

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=flat-square&logo=windows11&logoColor=white)](https://github.com/AmirRezaEskandarani/windows-clock-widget-modern)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![WebView2](https://img.shields.io/badge/Renderer-Edge%20WebView2-0078D7?style=flat-square)](https://developer.microsoft.com/en-us/microsoft-edge/webview2/)
[![License: MIT](https://img.shields.io/badge/License-MIT-22C55E?style=flat-square)](LICENSE)
[![Download Latest](https://img.shields.io/github/v/release/AmirRezaEskandarani/windows-clock-widget-modern?label=Download%20Latest&color=0284C7&style=flat-square)](https://github.com/AmirRezaEskandarani/windows-clock-widget-modern/releases/latest)

<p>
  <a href="https://github.com/AmirRezaEskandarani/windows-clock-widget-modern/releases/latest/download/ModernClockWidget-Setup.exe"><strong>⬇️ Download Installer (Setup.exe)</strong></a>
  &nbsp;&nbsp;•&nbsp;&nbsp;
  <a href="https://github.com/AmirRezaEskandarani/windows-clock-widget-modern/releases/latest/download/ModernClockWidget.exe"><strong>📦 Download Portable (.exe)</strong></a>
</p>

![Windows 11 Analog Clock Themes](assets/themes-preview-v2.webp)

</div>

---

## ✨ Highlights

- **True Floating Desktop Widgets** — Frameless, DWM-transparent windows (`DwmExtendFrameIntoClientArea`) with zero titlebars or taskbar clutter.
- **8 Handcrafted Vector Themes** — Switch themes per clock in real time from the modern dark right-click menu.
- **Multi-Clock & Independent Time Zones** — Run as many clocks as you want simultaneously, each with its own IANA time zone (e.g., `Asia/Tehran`, `Europe/London`, `America/New_York`, `Asia/Tokyo`).
- **Custom Dial Labels** — Display either the time zone name or a custom name in the center of the dial in **Subtle** (faint) or **Bold** (pill badge) style.
- **Custom Colors with Auto-Contrast** — 8 Accent Colors + 11 Background Colors with automatic light/dark ink adaptation.
- **Low Resource Footprint:**
  - Single shared WebView2 renderer process (`--renderer-process-limit=1`)
  - Cached `Intl.DateTimeFormat` and SVG DOM references (zero per-frame allocations)
  - Optional **1 Hz tick mode** (turn off *Smooth Second Hand* for minimal CPU usage)
- **Smart Screen Bounds, Win+D Persistence & Settings** — Multi-monitor and `PerMonitorV2` DPI aware; stays visible on the desktop when pressing `Win + D` (Show Desktop), and saves settings automatically in `%AppData%\ModernClockWidget\settings.json`.

---

## 🎨 Built-in Themes

| # | Theme | Style & Visual Character |
|:-:|:---|:---|
| 1 | **Glassmorphism** | Frosted translucent glass with diagonal specular sheen and glowing second hand |
| 2 | **Modern Neon** | Electric gradient outer ring, multi-layer neon halo, and glowing date pill |
| 3 | **Swiss Minimalist Light** | Ceramic matte white dial with 60 precision ticks and iconic lollipop second hand |
| 4 | **Titanium Chronograph** | Brushed `conic-gradient` metallic bezel, sunray dial, and 6 o'clock seconds subdial |
| 5 | **Pastel Claymorphism** | Soft round 3D claymorphic dial with multi-layer `inset` shadows |
| 6 | **Classic Luxury Gold** | Matte charcoal dial with brushed-gold bezel and warm-orange second hand |
| 7 | **Retro Pilot** | Aviator dial with 12 o'clock triangle marker and bold `3 / 6 / 9` numerals |
| 8 | **Minimal Frosted White** | Clean frosted-white glass dial tailored for light wallpapers |

---

## 🖱️ Controls & Customization

| Action | Result |
|:---|:---|
| **Left-Click & Drag** | Move any clock anywhere on screen (automatically clamped inside monitor bounds) |
| **Right-Click on Clock** | Open modern dark menu: Theme, Accent Color, Background Color, Time Zone, Label, Size (`160–340 px`), Opacity, Date, Smooth Seconds, Always on Top, Lock Position, Add/Remove Clock, About (GitHub) |
| **System Tray Icon** | Add new clocks, bring all clocks to front, toggle *Run at Windows Startup*, or exit |

---

## 🚀 Quick Start

### Option 1: Windows Setup Wizard (Recommended)
1. Download `ModernClockWidget-Setup.exe` from **Releases**.
2. Run the installer — choose your install path, Desktop/Start Menu shortcuts, and *Run at Windows Startup*.
3. Uninstall anytime from **Windows Settings → Installed Apps** (`Uninstall.exe --uninstall`).

### Option 2: Portable Single-File `.exe`
1. Download `ModernClockWidget.exe` from **Releases** (or build from source below).
2. Double-click `ModernClockWidget.exe` — the floating widget appears directly on your desktop.
3. Right-click the clock to customize it or enable **Run at Windows Startup**.

### Option 3: Preview Directly in Browser
Open `index.html` in Microsoft Edge or Google Chrome for an instant browser canvas preview.  
*(For a Persian RTL setup guide, open `guide.html`.)*

---

## 🛠️ Build from Source

**Prerequisites:**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Microsoft Edge WebView2 Runtime (pre-installed on Windows 11; supported on Windows 10 1809+)

```powershell
git clone https://github.com/AmirRezaEskandarani/windows-clock-widget-modern.git
cd windows-clock-widget-modern

# 1. Build & publish the floating desktop widget
dotnet publish ModernClockWidget.csproj -c Release -r win-x64 --no-self-contained -o publish

# 2. (Optional) Build the Windows Setup Wizard
dotnet publish installer/ModernClockWidgetSetup.csproj -c Release -r win-x64 --no-self-contained -o publish
```

The outputs will be generated at `publish\ModernClockWidget.exe` and `publish\ModernClockWidget-Setup.exe`.

---

## 📁 Project Structure

```text
windows-clock-widget-modern/
├── .github/
│   └── workflows/
│       └── release.yml                 # Automated GitHub Actions build & release
├── assets/
│   ├── app.ico                         # Multi-resolution application icon
│   └── themes-preview-v2.webp          # 8-theme visual showcase
├── fonts/
│   └── Vazirmatn.woff2                 # Offline font for guide.html
├── installer/
│   ├── ModernClockWidgetSetup.csproj   # Single-file Windows Setup Wizard project
│   └── Program.cs                      # Installer UI, shortcuts & uninstaller
├── index.html                          # Widget & browser canvas entry point
├── styles.css                          # All 8 clock themes & responsive styling
├── app.js                              # Clock rendering, time zones, drag & context menu
├── guide.html                          # Persian (RTL) interactive setup guide
├── Program.cs                          # .NET 8 WinForms + DWM-transparent WebView2 host
├── ModernClockWidget.csproj            # Single-file .NET 8 project configuration
├── LICENSE                             # MIT License
└── .gitignore
```

---

## ⭐ Support & Contributing

If you like this project or find it useful on your Windows desktop, please consider **giving it a Star ⭐** or **Forking 🍴** it on GitHub — it helps others discover the project!  
Contributions, theme ideas, and pull requests are always welcome.

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
