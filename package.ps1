# Builds the release zip: release\DoW4-BeamColours-<version>.zip (BepInEx\plugins\DoW4.BeamColours\...), its SHA-256 and
# the DLL's, and release\release-notes.md for the GitHub release (the distribute workflow sends the same zip to Nexus).
# The build needs the BepInEx interop assemblies of an installed game and the shared source in
# ..\..\dow4painter.com\mod\BeamColours (github.com/Uriel1339/dow4painter-ingame), so releases are built on a PC.
#   .\package.ps1                     version from the csproj
#   .\package.ps1 -Notes changes.md   prepend a changelog to the release notes
# Then: gh release create v<version> release\DoW4-BeamColours-<version>.zip -F release\release-notes.md
param(
  [string]$Notes = ""
)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$proj = Join-Path $root "Beams.csproj"
$version = ([xml](Get-Content $proj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$plugin = Select-String -Path (Join-Path $root "Plugin.cs") -Pattern 'Version = "([^"]+)"'
if ($plugin.Matches[0].Groups[1].Value -ne $version) {
  throw "Plugin.cs says $($plugin.Matches[0].Groups[1].Value), the csproj says $version"
}

dotnet build $proj -c Release -p:SkipCopyToGame=true | Out-Host
if ($LASTEXITCODE -ne 0) { throw "build failed" }
$out = Join-Path $root "bin\Release\net6.0"

$release = Join-Path $root "release"
$stage = Join-Path $release "stage"
$target = Join-Path $stage "BepInEx\plugins\DoW4.BeamColours"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $out "DoW4.BeamColours.dll") $target
# The Necron lightning shader (Lightning.cs loads it from next to the DLL), built with the Painter's shaders\build.sh.
$bundle = Join-Path $root "bundles\dow4-beamcolours"
if (-not (Test-Path $bundle)) { throw "no shader bundle at $bundle" }
Copy-Item $bundle $target
Copy-Item (Join-Path $root "README.md") $target

$zip = Join-Path $release "DoW4-BeamColours-$version.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage "BepInEx") -DestinationPath $zip
$zipHash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
$dllHash = (Get-FileHash (Join-Path $target "DoW4.BeamColours.dll") -Algorithm SHA256).Hash.ToLower()
Remove-Item $stage -Recurse -Force

$body = ""
if ($Notes -ne "") { $body = (Get-Content $Notes -Raw).Trim() + "`n`n" }
$body += @"
**Requirements:** the [BepInEx Pack for Dawn of War IV](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2). Optional: [DoW4Painter.com Integration](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/37) for colours per Army Painter scheme.

**Install:** extract the zip into the folder that contains ``DawnOfWar4.exe``. Updating: extract over the old version (your colours.json stays).

**SHA-256**
- ``DoW4-BeamColours-$version.zip``: ``$zipHash``
- ``BepInEx/plugins/DoW4.BeamColours/DoW4.BeamColours.dll``: ``$dllHash``

Check a download in PowerShell with ``Get-FileHash <file>``.
"@
$body | Set-Content (Join-Path $release "release-notes.md")
Write-Host "zip:   $zip"
Write-Host "sha256 zip $zipHash"
Write-Host "sha256 dll $dllHash"
Write-Host "notes: $(Join-Path $release 'release-notes.md')"
