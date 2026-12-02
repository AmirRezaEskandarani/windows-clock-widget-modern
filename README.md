# Windows 11 Analog Clock Widgets

Lightweight, high-DPI floating analog clock desktop widgets for Windows 11 built with **HTML5 / CSS3 / SVG** and a minimal **.NET 8 + WebView2** transparent desktop host.

---

## Features

- **8 Built-in Clock Themes:**
  1. **Glassmorphism** — Frosted translucent glass with diagonal specular sheen and glowing second hand
  2. **Modern Neon** — Electric gradient outer ring with multi-layer neon halo and digital date pill
  3. **Swiss Minimalist Light** — Ceramic matte white dial with precision 60-tick markings and lollipop second hand
  4. **Titanium Chronograph** — Brushed `conic-gradient` metallic bezel, sunray dial, and 6 o'clock seconds subdial
  5. **Pastel Claymorphism** — Soft round 3D claymorphic dial with multi-layer `inset` lighting
  6. **Classic Luxury Gold** — Matte charcoal dial with brushed-gold bezel and warm-orange second hand
  7. **Retro Pilot** — Aviator dial with 12 o'clock triangle marker and bold `3 / 6 / 9` numerals
  8. **Minimal Frosted White** — Clean frosted-white glass dial designed for light wallpapers
- **Customizable Colors:** 8 Accent Color presets and 11 Background Color presets with automatic light/dark ink contrast.
- **Multi-Clock & Per-Clock Time Zones:** Spawn multiple independent clock widgets simultaneously, each with its own IANA time zone (e.g., `Asia/Tehran`, `Europe/London`, `America/New_York`, `Asia/Tokyo`) and optional city label.
- **Low Resource Usage:**
  - Single shared WebView2 renderer process (`--renderer-process-limit=1`)
  - Cached `Intl.DateTimeFormat` and SVG DOM references (zero per-frame allocations)
  - Optional 1 Hz tick mode (disable *Smooth Second Hand* for ultra-low CPU)
- **Desktop Integration:**
  - Frameless DWM-transparent floating windows (`DwmExtendFrameIntoClientArea`)
  - Real-time screen-edge clamping (multi-monitor & PerMonitorV2 DPI aware)
  - Persistent settings in `%AppData%\ModernClockWidget\settings.json`
  - System Tray icon & optional *Run at Windows Startup*

---

## Project Structure

```text
windows clock widget modern/
├── index.html                  # Widget & browser canvas entry point
├── styles.css                  # All 8 clock themes & responsive styling
├── app.js                      # Clock rendering, time zones, drag & context menu
├── guide.html                  # Persian (RTL) usage & setup guide
├── fonts/
│   └── Vazirmatn.woff2         # Offline Persian font for guide.html
├── Program.cs                  # .NET 8 WinForms + DWM-transparent WebView2 desktop host
├── ModernClockWidget.csproj    # Single-file .NET 8 project configuration
└── .gitignore
```

---

## Running & Building

### 1. Run Directly in Browser
Open `index.html` in Microsoft Edge or Google Chrome to preview and customize clocks in-browser.

### 2. Build & Publish Single-File Desktop Widget (`.exe`)
Requires **.NET 8 SDK** and **Microsoft Edge WebView2 Runtime** (pre-installed on Windows 11):

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --no-self-contained -o publish
```

Run `publish\ModernClockWidget.exe`, then **right-click** any clock to customize its theme, colors, time zone, label, size, opacity, or add more clocks.

For a Persian interactive setup guide, open `guide.html`.
