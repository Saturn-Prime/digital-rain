# Digital Rain - install as a Steam Big Picture screensaver on Windows (also Steam Deck running Windows).
#
#   From the release zip / a git checkout:   powershell -ExecutionPolicy Bypass -File install-steam-bigpicture.ps1
#   One-liner:                               irm https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main/steam/install-steam-bigpicture.ps1 | iex
#
# Then: Big Picture > Settings > Customization > Screensaver > digital-rain  (restart Steam if it isn't listed).
# Uninstall: delete <Steam>\config\uioverrides\screensavers\digital-rain
$ErrorActionPreference = 'Stop'
$raw = 'https://raw.githubusercontent.com/Saturn-Prime/digital-rain/main'

$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
if (-not $steam) { $steam = Join-Path ${env:ProgramFiles(x86)} 'Steam' }
$steam = $steam -replace '/', '\'
if (-not (Test-Path $steam)) { throw "Steam folder not found ($steam)." }

$dest = Join-Path $steam 'config\uioverrides\screensavers\digital-rain'
New-Item -ItemType Directory -Force $dest | Out-Null

$here = $PSScriptRoot
$page = $null
if ($here -and (Test-Path (Join-Path $here 'digital-rain\index.html'))) {          # release zip layout
    $page = Join-Path $here 'digital-rain\index.html'; $cfg = Join-Path $here 'digital-rain\settings.js'
} elseif ($here -and (Test-Path (Join-Path $here '..\web\index.html'))) {          # git checkout layout
    $page = Join-Path $here '..\web\index.html'; $cfg = Join-Path $here 'settings.js'
}

if ($page) {
    Copy-Item $page (Join-Path $dest 'index.html') -Force
    if (-not (Test-Path (Join-Path $dest 'settings.js'))) { Copy-Item $cfg $dest }   # keep your edits on reinstall
} else {
    Invoke-WebRequest "$raw/web/index.html" -OutFile (Join-Path $dest 'index.html') -UseBasicParsing
    if (-not (Test-Path (Join-Path $dest 'settings.js'))) {
        Invoke-WebRequest "$raw/steam/settings.js" -OutFile (Join-Path $dest 'settings.js') -UseBasicParsing
    }
}

Write-Host "Installed to $dest"
Write-Host "Select it in Big Picture: Settings > Customization > Screensaver > digital-rain (restart Steam if it isn't listed)."
