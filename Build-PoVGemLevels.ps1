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
    [string]$OutDir,
    # 2.4.1: das Shader-Buendel von Black Hole nicht einbetten, auch wenn Tools\BlackHoleVorbau\bundle\senf_hole_look da ist
    [switch]$OhneHoleBundle
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $here)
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
$gameRefs = @('assembly_valheim.dll', 'UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.ImageConversionModule.dll', 'UnityEngine.PhysicsModule.dll', 'SoftReferenceableAssets.dll', 'netstandard.dll', 'UnityEngine.UI.dll', 'UnityEngine.UIModule.dll', 'Unity.TextMeshPro.dll', 'assembly_utils.dll', 'assembly_guiutils.dll', 'UnityEngine.InputLegacyModule.dll', 'UnityEngine.TextRenderingModule.dll', 'UnityEngine.ParticleSystemModule.dll', 'UnityEngine.AssetBundleModule.dll') | ForEach-Object { Join-Path $managed $_ } | Where-Object { Test-Path $_ }
# PhysicsModule seit 1.6.0 (On Spell Cast zielt per Raycast)
foreach ($n in 'assembly_valheim.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.PhysicsModule.dll') { if (-not ($gameRefs | Where-Object { $_ -like "*\$n" })) { throw "$n fehlt in $managed." } }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

$dll = Join-Path $out 'PoVGemLevels.dll'
$refArgs = @(("/r:" + (Join-Path $core 'BepInEx.dll')), ("/r:" + (Join-Path $core '0Harmony.dll')), ("/r:" + $jotunn), '/r:System.dll', '/r:System.Core.dll') +
           ($gameRefs | ForEach-Object { "/r:$_" })
# Icons (eigene Grafik aus Tools\PoVIconForge\Make-Icons.ps1 -Install) als Ressourcen "icons.<datei>.png" einbetten
# 2.4.0: die Icons der zehn Stab-Gems (hex_/item_senf-granted-*.png) bleiben in icons\png liegen, kommen aber nicht mehr ins Paket
$icons = @(Get-ChildItem (Join-Path $here 'icons\png') -Filter '*.png' | Where-Object { -not $_.Name.StartsWith('_') -and $_.Name -notlike '*senf-granted-*' })
if ($icons.Count -lt 153) { throw "Zu wenige Icons in icons\png ($($icons.Count)). Erst Tools\PoVIconForge\Make-Icons.ps1 -Install." }
$resArgs = $icons | ForEach-Object { "/resource:$($_.FullName),icons.$($_.Name)" }
# 1.6.0: alle Quellen in src\ (PoVGemLevels.cs = Kern, PoVGemLevels.Pack.cs = Gem-Paket 1.6.0)
$srcFiles = @(Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
# Stufe 5: Modelle der Geisterwaffen aus derselben Quelle wie die Vorschau (model\src, ohne PreviewKit)
$srcFiles += @((Join-Path $here 'model\src\Geometry.cs'), (Join-Path $here 'model\src\GhostDesigns.cs'))
# 2.4.1: Sicht-Modul fuer Black Hole (Senfdeckel.BlackHoleLook) aus Tools\BlackHoleVorbau\src: eine Quelle, keine Kopie.
# Braucht die Referenzen UnityEngine.ParticleSystemModule und UnityEngine.AssetBundleModule (oben in $gameRefs).
$holeDir = Join-Path $root 'Tools\BlackHoleVorbau'
$holeSrc = @('HolePlan.cs', 'HoleTex.cs', 'HoleAssets.cs', 'HoleLook.cs', 'HoleLookValheim.cs') | ForEach-Object { Join-Path $holeDir "src\$_" }
foreach ($h in $holeSrc) { if (-not (Test-Path $h)) { throw "Quelle des Black-Hole-Vorbaus fehlt: $h" } }
$srcFiles += $holeSrc
# Shader-Buendel fuer die Lichtbeugung (Variante C): wird eingebettet, sobald es gebaut ist (Bau nur im Terminal des Nutzers,
# Tools\BlackHoleVorbau\Build-HoleBundle.ps1). Fehlt es, ist der Bau trotzdem vollstaendig: dann zeichnet das Modul Variante B.
# Der Ressourcen-Name muss auf "senf_hole_look" enden. -OhneHoleBundle laesst es auch dann weg, wenn die Datei da ist.
$holeBundle = Join-Path $holeDir 'bundle\senf_hole_look'
$holeRes = @()
if (-not $OhneHoleBundle -and (Test-Path -LiteralPath $holeBundle -PathType Leaf)) { $holeRes = @('/resource:"' + $holeBundle + '",blackhole.senf_hole_look') }
# 2.3.0: Antwortdatei fuer csc. Mit ueber 260 Icons wird die Befehlszeile sonst zu lang (Windows: 32767 Zeichen).
$rsp = Join-Path ([IO.Path]::GetTempPath()) ("povgemlevels-" + [Guid]::NewGuid().ToString('N') + ".rsp")
$rspLines = @('/target:library', '/platform:anycpu', '/optimize+', '/codepage:65001', '/warnaserror+', ('/out:"' + $dll + '"')) +
            ($refArgs | ForEach-Object { $_ -replace '^/r:(.*)$', '/r:"$1"' }) +
            ($resArgs | ForEach-Object { $_ -replace '^/resource:(.*),(icons\..*)$', '/resource:"$1",$2' }) +
            $holeRes +
            ($srcFiles | ForEach-Object { '"' + $_ + '"' })
[IO.File]::WriteAllLines($rsp, [string[]]$rspLines, (New-Object Text.UTF8Encoding($false)))
& $csc /nologo "@$rsp"
$cscExit = $LASTEXITCODE
Remove-Item $rsp -Force -ErrorAction SilentlyContinue
if ($cscExit -ne 0) { throw 'Kompilieren fehlgeschlagen.' }


$lines = foreach ($f in Get-ChildItem $out -File) { '{0}  {1}  {2} Byte' -f (Get-FileHash $f.FullName -Algorithm SHA256).Hash, $f.Name, $f.Length }
if (-not $OutDir) { $lines | Set-Content (Join-Path $here 'dist\Senfdeckel-PoVGemLevels.sha256.txt') -Encoding ASCII }
$lines | ForEach-Object { Write-Host $_ }
Write-Host ("Black Hole Shader-Buendel: " + $(if ($holeRes.Count -gt 0) { "eingebettet, SHA256 " + (Get-FileHash $holeBundle).Hash } else { "nicht eingebettet (das Modul zeichnet Variante B)" }))
Write-Host "Gebaut: $out (gegen BepInEx aus $($bep.name) $($bep.version), Valheim aus server\)"
