# Digital Rain

Classic green "digital rain" — falling glyph columns with glowing heads — as a **Windows screensaver**, a **Steam screensaver** (SteamOS Game Mode / Big Picture on Windows and Linux), and a plain **web page**. All three run the same single-file WebGL renderer.

![Digital Rain screenshot](docs/screenshot.png)

What makes it look right rather than like a generic falling-text effect:

- **Glyphs stay put.** They sit on a fixed grid; what moves is a bright cursor that steps down one cell at a time, stamping a fresh glyph where it lands.
- **Near-white heads, long green wakes** that fade non-linearly, with glyphs in the wake mutating in place.
- **Mirrored half-width katakana** mixed with numerals and a few symbols.
- **Several drops per column**, each at its own speed, so columns overlap and drift out of phase.
- **Three-level bloom**, so heads bleed light like a phosphor screen.

No dependencies, no network access, no fonts bundled — glyphs come from fonts already on the system (MS Gothic / Yu Gothic on Windows, Noto Sans CJK on SteamOS and most Linux).

---

## Install

Download from the **[latest release](https://github.com/Saturn-Prime/digital-rain/releases/latest)**.

### Windows screensaver

1. Download **`DigitalRain-windows.zip`** and extract it somewhere permanent (for example `C:\Users\<you>\Screensavers\`). Windows runs the screensaver from wherever the file is, so don't leave it in Downloads if you clean that folder.
2. Right-click **`DigitalRain.scr`** → **Install**. Windows' *Screen Saver Settings* opens with Digital Rain selected.
3. Set the wait time. **Settings…** opens options for glyph size, speed, density, glow and a frame-rate cap.

Requirements: Windows 10 or 11 (x64) with the **Microsoft Edge WebView2 Runtime**, which is preinstalled on Windows 11 and on up-to-date Windows 10. If it's missing, get it from [Microsoft](https://developer.microsoft.com/microsoft-edge/webview2/).

The `.scr` isn't code-signed, so the first run may show a SmartScreen prompt (**More info → Run anyway**). It runs on every monitor and closes on mouse movement, a click or a key press.

Uninstall: pick a different screensaver, then delete the `.scr`. Settings live in `HKCU\Software\DigitalRain`, cached files in `%LOCALAPPDATA%\DigitalRain`.

### Steam — SteamOS Game Mode (Steam Deck)

Requires a Steam client with custom screensaver support (October 2026 or newer).

1. Switch to **Desktop Mode** and open **Konsole**.
2. Run:
   ```sh
   curl -fsSL https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main/steam/install-steamos.sh | sh
   ```
   Or download **`digital-rain-steam.zip`**, extract it, and run `sh install-steamos.sh` inside the extracted folder. No `sudo` needed; it installs to `~/.steam/root/config/uioverrides/screensavers/digital-rain`. The same script works for Big Picture on desktop Linux, including Flatpak and Snap Steam (set `STEAM_DIR=/path/to/Steam` if it can't find your install).
3. Return to Game Mode → **Settings → Customization → Screensaver → digital-rain**. If it isn't listed, restart Steam (or reboot).

Uninstall: `rm -rf ~/.steam/root/config/uioverrides/screensavers/digital-rain`

### Steam — Big Picture on Windows (including a Steam Deck running Windows)

1. Open PowerShell and run:
   ```powershell
   irm https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main/steam/install-steam-bigpicture.ps1 | iex
   ```
   Or download **`digital-rain-steam.zip`**, extract it, and run `powershell -ExecutionPolicy Bypass -File install-steam-bigpicture.ps1`. It finds your Steam folder and installs to `<Steam>\config\uioverrides\screensavers\digital-rain`.
2. In **Big Picture → Settings → Customization → Screensaver**, pick **digital-rain**. Restart Steam if it isn't listed.

Uninstall: delete `<Steam>\config\uioverrides\screensavers\digital-rain`.

**Manual install, any OS:** copy the `digital-rain` folder from the Steam zip into your Steam install's `config/uioverrides/screensavers/` folder. Steam lists every folder there that contains an `index.html`.

### Steam settings

Edit `settings.js` in the installed `digital-rain` folder, then select the screensaver again (or restart Steam):

```js
window.RAIN_CFG = {
  size: 22,      // glyph row height in px (8-120)
  speed: 1,      // rain speed multiplier (0.1-5)
  bloom: 1,      // glow strength, 0 = off (0-3)
  density: 1,    // how busy the columns are (0.2-3)
  fps: 30        // frame cap; 0 = display refresh
};
```

The 30 fps default saves battery on a Deck and looks the same, because the rain advances one whole cell at a time. Re-running the installer updates the page but keeps your `settings.js`.

Steam's own idle timers (separate for battery and AC) and the *disable screensaver while in game* option decide when it appears; Steam closes it on any input.

### Web page

Open `web/index.html` in any browser with WebGL2. **F** or double-click toggles fullscreen, **Space** pauses, **+ / −** changes speed and **B** toggles the glow. URL parameters set the same options: `index.html?size=30&speed=1.2&bloom=1.5&density=1&fps=0`.

---

## Build from source (Windows)

```powershell
powershell -ExecutionPolicy Bypass -File windows\build.ps1
```

Uses the C# compiler that ships with Windows (.NET Framework 4.x), so no SDK install is needed. On first run it downloads the pinned `Microsoft.Web.WebView2` NuGet package into `lib\`. Output goes to `dist\`: `DigitalRain-windows.zip` and `digital-rain-steam.zip`.

The `.scr` embeds the page and the WebView2 SDK DLLs as resources, so it's a single file. It accepts the standard screensaver arguments: `/s` fullscreen, `/p <hwnd>` settings-dialog preview, `/c` settings. It also accepts `/w` to run in a test window. Launching a `.scr` from Explorer or `Start-Process` always passes `/S`; start the process without the shell to try the other modes.

## Layout

```
web/index.html                      the renderer (single file, WebGL2)
windows/DigitalRain.cs              screensaver host: one WebView2 window per monitor
windows/build.ps1                   builds dist/
steam/settings.js                   Steam-mode defaults
steam/install-steamos.sh            Steam installer, SteamOS / Linux
steam/install-steam-bigpicture.ps1  Steam installer, Windows
```

## License

MIT — see [LICENSE](LICENSE). The Windows build embeds the Microsoft WebView2 SDK, whose BSD-style license and notices ship in the release zip under `third-party/`.

An independent fan-made screensaver, not affiliated with or endorsed by any film studio.
