<#
.SYNOPSIS
Baut das Plugin "PoV Gem Levels" nach Tools\PoVGemLevels\dist\Senfdeckel-PoVGemLevels\.

.DESCRIPTION
- Kompiliert mit dem in Windows enthaltenen csc.exe (.NET Framework 4, C# 5), wie PoV Ring Cells und Ancient Seed Drops.
- Referenzen: BepInEx.dll und 0Harmony.dll aus dem BepInExPack in downloads\ (Version laut Tools\mods.json),
  seit 1.4.2 Jotunn.dll (Config-Sync) ebenfalls aus downloads\ laut Tools\mods.json,
  assembly_valheim.dll und UnityEngine-Dateien aus server\valheim_server_Data\Managed.
  Path of Valheiman wird nicht referenziert, das Plugin spricht es zur Laufzeit per Reflection an.
- Ergebnis: dist\Senfdeckel-PoVGemLevels\PoVGemLevels.dll und dist\Senfdeckel-PoVGemLevels.sha256.txt.
  Gehoert nach BepInEx\plugins\Senfdeckel-PoVGemLevels\ bei allen Spielern und auf dem Server.

.EXAMPLE
.\Tools\PoVGemLevels\Build-PoVGemLevels.ps1
#>
[CmdletBinding()]
param(
    # 2.0.0: Zwischenbau in einen anderen Ordner (ohne sha256-Datei in dist\); leer = dist\Senfdeckel-PoVGemLevels
    [string]$OutDir
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $here)) # linie-2.3.3: eine Ebene tiefer
$src = Join-Path $here 'src'
$out = if ($OutDir) { $OutDir } else { Join-Path $here 'dist\Senfdeckel-PoVGemLevels' }

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }

$mods = Get-Content (Join-Path $root 'Tools\mods.json') -Raw | ConvertFrom-Json
$bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
$core = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core" -f $bep.namespace, $bep.name, $bep.version)
foreach ($n in 'BepInEx.dll', '0Harmony.dll') { if (-not (Test-Path (Join-Path $core $n))) { throw "$n fehlt in $core. Erst Tools\Install-Mods.ps1 -DownloadOnly." } }
# 1.4.2: Jotunn fuer den Config-Sync (Version laut Tools\mods.json, aus dem Thunderstore-Download)
$jot = $mods.packages | Where-Object { $_.name -eq 'Jotunn' } | Select-Object -First 1
$jotunn = Join-Path $root ("downloads\{0}-{1}-{2}\extracted\plugins\Jotunn.dll" -f $jot.namespace, $jot.name, $jot.version)
if (-not (Test-Path $jotunn)) { throw "Jotunn.dll fehlt: $jotunn. Erst Tools\Install-Mods.ps1 -DownloadOnly." }
$managed = Join-Path $root 'server\valheim_server_Data\Managed'
$gameRefs = @('assembly_valheim.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.ImageConversionModule.dll', 'UnityEngine.PhysicsModule.dll', 'SoftReferenceableAssets.dll', 'netstandard.dll', 'UnityEngine.UI.dll', 'UnityEngine.UIModule.dll', 'Unity.TextMeshPro.dll', 'assembly_utils.dll', 'assembly_guiutils.dll', 'UnityEngine.InputLegacyModule.dll', 'UnityEngine.TextRenderingModule.dll') | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
# PhysicsModule seit 1.6.0 (On Spell Cast zielt per Raycast)
foreach ($n in 'assembly_valheim.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.PhysicsModule.dll') { if (-not ($gameRefs | Where-Object { $_ -like "*\$n" })) { throw "$n fehlt in $managed." } }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVGemLevels.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), ("/r:" + $jotunn), '/r:System.dll', '/r:System.Core.dll') +
           ($gameRefs | ForEach-Object { "/r:$_" })
# Icons (eigene Grafik aus Tools\PoVIconForge\Make-Icons.ps1 -Install) als Ressourcen "icons.<datei>.png" einbetten
$icons = @(Get-ChildItem (Join-Path $here 'icons\png') -Filter '*.png' | Where-Object { -not $_.Name.StartsWith('_') })
if ($icons.Count -lt 153) { throw "Zu wenige Icons in icons\png ($($icons.Count)). Erst Tools\PoVIconForge\Make-Icons.ps1 -Install." }
$resArgs = $icons | ForEach-Object { "/resource:$($_.FullName),icons.$($_.Name)" }
# 1.6.0: alle Quellen in src\ (PoVGemLevels.cs = Kern, PoVGemLevels.Pack.cs = Gem-Paket 1.6.0)
$srcFiles = @(Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
# Stufe 5: Modelle der Geisterwaffen aus derselben Quelle wie die Vorschau (model\src, ohne PreviewKit)
$srcFiles += @((Join-Path $here 'model\src\Geometry.cs'), (Join-Path $here 'model\src\GhostDesigns.cs'))
# 2.3.0: Antwortdatei fuer csc. Mit ueber 260 Icons wird die Befehlszeile sonst zu lang (Windows: 32767 Zeichen).
$rsp = Join-Path ([IO.Path]::GetTempPath()) ("povgemlevels-" + [Guid]::NewGuid().ToString('N') + ".rsp")
$rspLines = @('/target:library', '/platform:anycpu', '/optimize+', '/codepage:65001', '/warnaserror+', ('/out:"' + $dll + '"')) +
            ($refArgs | ForEach-Object { $_ -replace '^/r:(.*)$', '/r:"$1"' }) +
            ($resArgs | ForEach-Object { $_ -replace '^/resource:(.*),(icons\..*)$', '/resource:"$1",$2' }) +
            ($srcFiles | ForEach-Object { '"' + $_ + '"' })
[IO.File]::WriteAllLines($rsp, [string[]]$rspLines, (New-Object Text.UTF8Encoding($false)))
& $csc /nologo "@$rsp"
$cscExit = $LASTEXITCODE
Remove-Item $rsp -Force -ErrorAction SilentlyContinue
if ($cscExit -ne 0) { throw 'Kompilieren fehlgeschlagen.' }


$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
if (-not $OutDir) { $lines | Set-Content (Join-Path $here 'dist\Senfdeckel-PoVGemLevels.sha256.txt') -Encoding ASCII }
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Gebaut: $out (gegen BepInEx aus $($bep.name) $($bep.version), Valheim aus server\)"
