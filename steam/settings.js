// Digital Rain - Steam screensaver settings.
// Edit, then re-select the screensaver (or restart Steam) to apply.
window.RAIN_MODE = 'steam';   // Steam dismisses the screensaver; the page never exits on its own
window.RAIN_CFG = {
  size: 22,      // glyph row height in px (8-120)
  speed: 1,      // rain speed multiplier (0.1-5)
  bloom: 1,      // glow strength, 0 = off (0-3)
  density: 1,    // how busy the columns are (0.2-3)
  fps: 30        // frame cap; 0 = display refresh. 30 saves battery on a Deck and looks the same
};
