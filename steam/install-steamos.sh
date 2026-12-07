#!/bin/sh
# Digital Rain - install as a Steam screensaver (SteamOS Game Mode, or Big Picture on Linux). No sudo needed.
#
#   From the release zip / a git checkout:   sh install-steamos.sh
#   One-liner (Konsole in Desktop Mode):     curl -fsSL https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main/steam/install-steamos.sh | sh
#
# Then: Settings > Customization > Screensaver > digital-rain  (restart Steam if it isn't listed).
# Uninstall: rm -rf ~/.steam/root/config/uioverrides/screensavers/digital-rain   (path is printed on install)
set -e
RAW="https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main"

# Steam's data folder: native (SteamOS, distro packages), then Flatpak, then Snap. Override with STEAM_DIR=...
steam="${STEAM_DIR:-}"
if [ -z "$steam" ]; then
  for d in "$HOME/.steam/root" "$HOME/.local/share/Steam" "$HOME/.steam/steam" \
           "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam" \
           "$HOME/snap/steam/common/.local/share/Steam"; do
    if [ -d "$d/config" ]; then steam="$d"; break; fi
  done
fi
if [ -z "$steam" ] || [ ! -d "$steam" ]; then
  echo "Steam folder not found. Start Steam once, or run with STEAM_DIR=/path/to/Steam" >&2
  exit 1
fi

dest="$steam/config/uioverrides/screensavers/digital-rain"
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
