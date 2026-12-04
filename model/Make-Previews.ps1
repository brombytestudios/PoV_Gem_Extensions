<#
.SYNOPSIS
Rendert die Vorschau der Geisterwaffen (PoV Gem Extensions 1.6.0: E3 Geisterschwert, Wraith Stars, Phantom Bows).

.DESCRIPTION
Kompiliert model\src\*.cs (Baukasten kopiert aus Tools\PoVRecycler\model, Namespace PoVGemModel) mit dem Windows-csc
(.NET Framework 4, C# 5) und rendert nach model\preview\. Software-Renderer, keine fremden Grafiken, keine neue Software.

.EXAMPLE
.\Tools\PoVGemLevels\model\Make-Previews.ps1
#>
[CmdletBinding()]
param([string]$Out)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }
$obj = Join-Path $here 'obj'
if (-not $Out) { $Out = Join-Path $here 'preview' }
New-Item -ItemType Directory -Force $obj, $Out | Out-Null
$exe = Join-Path $obj 'GhostPreview.exe'
$srcFiles = @(Get-ChildItem (Join-Path $here 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
& $csc /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $exe) /r:System.Drawing.dll @srcFiles
if ($LASTEXITCODE -ne 0) { throw 'Kompilieren fehlgeschlagen.' }
& $exe $Out
if ($LASTEXITCODE -ne 0) { throw 'Rendern fehlgeschlagen.' }
