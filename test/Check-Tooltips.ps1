# Prueft den Tooltip-Dump der Sonde test\UncutProbe.cs (logs\gem-tooltips-2.0.7.txt) automatisch: Ausnahmen, offene Platzhalter, NaN,
# PoE-Begriffe, Satzzeichen, leere Texte, Werte ohne Level-Wachstum, sinkende Werte (Hinweis). Ergebnis siehe Docs\Gem-Tooltips-Befund.md.
param([string]$Dump = 'C:\Valheim\logs\gem-tooltips-2.0.7.txt', [string]$Out = (Join-Path $env:TEMP 'gem-tooltip-befunde.txt'))
$lines = Get-Content $Dump -Encoding UTF8
$gems = @(); $cur = $null
foreach ($l in $lines) {
  if ($l.StartsWith('=== ')) { $p = $l.Substring(4) -split ' \| '; $cur = [ordered]@{ Id = $p[0]; Name = $p[1]; Role = $p[2]; Tags = ($p[3] -replace '^Tags: ', ''); Cut = ($p[4] -replace '^Schneiden ab ', ''); Hidden = ($l -match '\| HIDDEN'); Text = ''; L = [ordered]@{} }; $gems += [pscustomobject]$cur; continue }
  if ($null -eq $cur) { continue }
  if ($l.StartsWith('TEXT: ')) { $gems[-1].Text = $l.Substring(6); continue }
  if ($l -match '^L(\d+): (.*)$') { $gems[-1].L[$matches[1]] = $matches[2] }
}
$f = New-Object System.Collections.ArrayList
function Add-F($g, $kind, $msg) { [void]$f.Add(('{0,-28} {1,-34} {2,-14} {3}' -f $g.Id, $g.Name, $kind, $msg)) }
$poe = 'mana|energy shield|life leech|\blife\b|Wrath|Hatred|Determination|Discipline|Herald of|Vaal|Exalted|Chaos Orb|Righteous Fire|Blade Vortex|Cyclone|Grace\b'
foreach ($g in $gems) {
  if ($g.Hidden) { continue }
  $all = ($g.L.Values -join ' ')
  if ($all -match 'AUSNAHME') { Add-F $g 'Ausnahme' ($all -replace '.*(AUSNAHME[^/]*).*', '$1') }
  if ($all -match '\{[a-zA-Z_0-9]+\}') { Add-F $g 'Platzhalter' ($matches[0]) }
  if ($all -cmatch '\bNaN\b|\bInfinity\b') { Add-F $g 'Zahl' ($matches[0]) }
  if (($g.Text + ' ' + $all) -match "(?i)$poe") { Add-F $g 'Begriff' ($matches[0]) }
  if (($g.Text + ' ' + $all) -match '  |\s[,.;:]|\.\.(?!\.)|,,') { Add-F $g 'Satzzeichen' ("'" + $matches[0] + "'") }
  if ([string]::IsNullOrWhiteSpace($g.L['1'])) { Add-F $g 'leer' 'Describe(L1) leer' }
  $plain = @($g.L.Values | ForEach-Object { ($_ -replace '<[^>]+>', '') })
  if ($plain.Count -ge 5 -and ($plain | Select-Object -Unique).Count -eq 1 -and $plain[0] -match '\d') { Add-F $g 'skaliert nicht' ('L1 = L20: ' + $plain[0].Substring(0, [Math]::Min(90, $plain[0].Length))) }
  # Zahlen L1 vs L20 an gleicher Stelle: sinkende Werte melden (Hinweis, Kosten/Abklingzeit duerfen sinken)
  $n1 = @([regex]::Matches(($plain[0]), '\d+(\.\d+)?') | ForEach-Object { [double]$_.Value }); $n20 = @([regex]::Matches(($plain[-1]), '\d+(\.\d+)?') | ForEach-Object { [double]$_.Value })
  if ($n1.Count -eq $n20.Count) { for ($i = 0; $i -lt $n1.Count; $i++) { if ($n20[$i] -lt $n1[$i]) { Add-F $g 'sinkt' ("Zahl " + ($i + 1) + ": L1 " + $n1[$i] + " -> L20 " + $n20[$i]); break } } }
  if ($g.Text -match '\{[a-zA-Z_0-9]+\}' -and $all -notmatch '\d') { Add-F $g 'Werte fehlen' 'Text mit Platzhaltern, Describe ohne Zahlen' }
}
$own = @($gems | Where-Object { $_.Id -like 'senf-*' }).Count
"Gems: $($gems.Count) (eigene senf-*: $own, versteckt: $(@($gems | Where-Object Hidden).Count)); Befunde: $($f.Count)" | Set-Content $Out -Encoding UTF8
$f | Sort-Object | Add-Content $Out -Encoding UTF8
Get-Content $Out | Select-Object -First 3
