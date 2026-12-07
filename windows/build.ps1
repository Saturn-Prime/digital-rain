# Builds the release files into dist\:
#   DigitalRain-windows.zip   DigitalRain.scr + licenses (WebView2 SDK notices)
#   digital-rain-steam.zip    Steam screensaver folder + install scripts
#
# Needs nothing beyond Windows: it uses the .NET Framework C# compiler that ships with Windows
# and downloads the Microsoft.Web.WebView2 NuGet package (pinned) into lib\ on first run.
#
#   powershell -ExecutionPolicy Bypass -File windows\build.ps1
param([string]$WebView2Version = '1.0.4370.26')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

$lib = Join-Path $root "lib\webview2-$WebView2Version"
if (-not (Test-Path "$lib\lib\net462\Microsoft.Web.WebView2.Core.dll")) {
    New-Item -ItemType Directory -Force $lib | Out-Null
    $zip = "$lib.zip"
    Write-Host "Downloading Microsoft.Web.WebView2 $WebView2Version ..."
    Invoke-WebRequest "https://www.nuget.org/api/v2/package/Microsoft.Web.WebView2/$WebView2Version" -OutFile $zip -UseBasicParsing
    Expand-Archive $zip $lib -Force
    Remove-Item $zip
}

# Zip with forward-slash entry names (Compress-Archive in Windows PowerShell 5 writes backslashes,
# which Linux tools on SteamOS extract as literal file names).
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function New-Zip([string]$src, [string]$zip) {
    $z = [System.IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        Get-ChildItem $src -Recurse -File | ForEach-Object {
            $name = $_.FullName.Substring($src.Length).TrimStart('\').Replace('\', '/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $name, 'Optimal')
        }
    } finally { $z.Dispose() }
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "C# compiler not found at $csc" }

$dist = Join-Path $root 'dist'
Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $dist | Out-Null

$core   = "$lib\lib\net462\Microsoft.Web.WebView2.Core.dll"
$wf     = "$lib\lib\net462\Microsoft.Web.WebView2.WinForms.dll"
$loader = "$lib\runtimes\win-x64\native\WebView2Loader.dll"
$page   = "$root\web\index.html"

& $csc /nologo /target:winexe /platform:x64 /optimize+ "/out:$dist\DigitalRain.scr" `
    "/r:$core" "/r:$wf" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll `
    "/resource:$core,Microsoft.Web.WebView2.Core.dll" "/resource:$wf,Microsoft.Web.WebView2.WinForms.dll" `
    "/resource:$loader,WebView2Loader.dll" "/resource:$page,index.html" `
    "$root\windows\DigitalRain.cs"
if ($LASTEXITCODE) { throw "csc failed ($LASTEXITCODE)" }

# Windows package: the .scr embeds the WebView2 SDK DLLs, so its license/notice travel with it.
$win = "$dist\win"; New-Item -ItemType Directory "$win\third-party" | Out-Null
Copy-Item "$dist\DigitalRain.scr", "$root\LICENSE" $win
Copy-Item "$lib\LICENSE.txt" "$win\third-party\WebView2-LICENSE.txt"
Copy-Item "$lib\NOTICE.txt"  "$win\third-party\WebView2-NOTICE.txt"
New-Zip $win "$dist\DigitalRain-windows.zip"
Remove-Item $win -Recurse

# Steam package (same page; settings.js switches it to Steam mode)
$st = "$dist\steam"; New-Item -ItemType Directory "$st\digital-rain" | Out-Null
Copy-Item $page "$st\digital-rain\index.html"
Copy-Item "$root\steam\settings.js" "$st\digital-rain\"
Copy-Item "$root\steam\install-steam-bigpicture.ps1", "$root\steam\install-steamos.sh", "$root\LICENSE" $st
New-Zip $st "$dist\digital-rain-steam.zip"
Remove-Item $st -Recurse

Get-ChildItem $dist | Format-Table Name, Length -AutoSize
