#!/bin/sh
# Digital Rain - install as a Steam screensaver (SteamOS Game Mode, or Big Picture on Linux). No sudo needed.
#
#   From the release zip / a git checkout:   sh install-steamos.sh
#   One-liner (Konsole in Desktop Mode):     curl -fsSL https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main/steam/install-steamos.sh | sh
#
# Then: Settings > Customization > Screensaver > digital-rain  (restart Steam if it isn't listed).
# Uninstall: rm -rf ~/.steam/root/config/uioverrides/screensavers/digital-rain
set -e
RAW="https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main"
dest="$HOME/.steam/root/config/uioverrides/screensavers/digital-rain"
here="$(cd "$(dirname "$0")" 2>/dev/null && pwd || pwd)"
mkdir -p "$dest"

page=""
if [ -f "$here/digital-rain/index.html" ]; then        # release zip layout
  page="$here/digital-rain/index.html"; cfg="$here/digital-rain/settings.js"
elif [ -f "$here/../web/index.html" ]; then            # git checkout layout
  page="$here/../web/index.html"; cfg="$here/settings.js"
fi

if [ -n "$page" ]; then
  cp -f "$page" "$dest/index.html"
  [ -f "$dest/settings.js" ] || cp "$cfg" "$dest/settings.js"     # keep your edits on reinstall
else
  curl -fsSL "$RAW/web/index.html" -o "$dest/index.html.tmp" && mv -f "$dest/index.html.tmp" "$dest/index.html"
  [ -f "$dest/settings.js" ] || curl -fsSL "$RAW/steam/settings.js" -o "$dest/settings.js"
fi

echo "Installed to $dest"
echo "Select it: Settings > Customization > Screensaver > digital-rain (restart Steam if it isn't listed)."
