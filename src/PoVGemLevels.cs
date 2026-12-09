// PoV Gem Extensions (Ordner, DLL und GUID heissen weiter PoVGemLevels): Gem-Level ueber Rang 5 (Kapazitaets-Gem bis 1.6.x),
// eigene Auren, Supports, Effekte und Flueche fuer Path of Valheiman 7.0.1 (Valheim 1.0.32).
//
// 2.4.5 (09.12.2026, Auftrag Manager 8, Entscheidung des Nutzers 14:24 "Jetzt blind reparieren"): Thunder Shaft unter PoV 7.5.x.
// Unter 7.5.0 kam fuer den Technik-Pfeil kein Character.Damage mehr mit gesetztem G23CRt.flying (kein Blitz-Sprung). Umgehung im
// Projectile.OnHit-Postfix (Gems23C.cs ThunderBypassOk/Shot23CHitPostfix): nur Pfeile, die der Thunder-Shaft-Angriff abgefeuert hat
// (G23CRt.shots, Id senf-tech-thunder-shaft), Collider eines Gegners, hoechstens ein Blitz je Schuss und Ziel (ShotInfo.Leaped,
// gemeinsam mit dem alten Weg), Zeitfenster ThunderBypassWindow. Startzeile "Thunder Shaft 2.4.5: ...". Sonst wie 2.4.4.
// 2.4.4 (08.12.2026, Auftrag Manager 7: Version 3.0.0 mit PoV 7.5.0; Docs\SkillGems-2.4.4-Bau.md). Vier Anpassungen an PoV 7.5.0:
// - GemRuntime.Shoot mit neun Parametern gebunden (ShootOf in Effects4.cs, Rueckfall acht); alle fuenf Aufrufe ueber den Helfer
//   Shoot; viertes Pflichtziel in MustCheck. PoVs Salven-Regel gilt damit auch fuer unsere Gems (Nutzer: "Ja, wie bei PoV").
// - Aura-Luft-Bit aus PoV gelesen (AloftBitOf: AuraLooks.AloftBit, 1024 statt fest 512).
// - Erstkill-Tabellen (TableDef.FirstKill) bleiben beim Loot-Einbau unberuehrt (Pack.cs AddAuraLoot, Uncut.cs MergeUncutTables).
// - Startzeile "PoV-Anbindung 2.4.4: ...". Sonst wie 2.4.3 (Stab-Zauber und Answering Heat unveraendert, Shader-Buendel gleich).
// 2.3.0 (06.12.2026, Auftrag Hauptchat ~17:45 nach den Entscheidungen des Nutzers): 37 Skill-Gems nach PoE-Vorbild in vier
// Stufen, siehe PoVGemLevels.Gems23.cs und Docs\SkillGems-2.3-Bau.md. Linie 2.2.5 liegt eingefroren in Tools\PoVGemLevels\linie-2.2.5,
// Bau nach dist-2.3.
// 2.2.5 (06.12.2026, Entscheidung des Nutzers ~16:50 nach dem Autopilot-Lauf 16:07: "Ja, in Bau T"): zwei Korrekturen in Gems22.
// - Astrid's Lead setzt den Stoss direkt in Character.m_pushForce. Ueber Character.ApplyPushback minderte PoVs KnockbackTaken.Push
//   den Stoss um die Rueckstoss-Minderung des Charakters (2,1 statt 5 m beim Spieltest-Charakter).
// - Doom und Damnation suchen ihre Ziele vom Fuss des Verfluchten, nicht von seiner Mitte: um grosse Gegner (Troll, Mitte 3,3 m hoch)
//   reichte der Radius am Boden sonst nur 2,3 statt 4 m.
// Alles andere wie 2.2.4. Linie 2.2.4 liegt eingefroren in Tools\PoVGemLevels\linie-2.2.4, Bau nach dist-2.2.5.
//
// 2.2.4 (06.12.2026, Entscheidung des Nutzers 13:00, Variante B): Mjoelnir brennt mit Afterburn aus Schlag + Blitz (der Keulenschlag
// zaehlt fuer die Brandflaeche wie ein Flaechentreffer, PoV bekommt ihn unveraendert). Linie 2.2.3 liegt eingefroren in
// Tools\PoVGemLevels\linie-2.2.3, Bau nach dist-2.2.4.
//
// 2.2.3 (06.12.2026, Entscheidung des Nutzers 11:40 ueber den Hauptchat): Afterburn wirkt an Einherjar Blades und Mjoelnir. Ihre
// Treffer bleiben fuer PoV Einzeltreffer (kein versteckter Flaechen-Mehrschaden); GE legt die Brandflaeche am Einschlag und
// sammelt bei vielen Treffern den Schaden (hoechstens alle 3 s eine Flaeche), siehe PoVGemLevels.SupportFix.cs. Linie 2.2.2
// liegt eingefroren in Tools\PoVGemLevels\linie-2.2.2, Bau nach dist-2.2.3.
//
// 2.2.2 (06.12.2026, Entscheidung des Nutzers ueber den Hauptchat): Einherjar Blades und Mjoelnir tragen Tag Area wie Astrid's Lead,
// damit Suchradius bzw. Sprungweite unter PoV 7.2 weiter mit Flaeche wachsen. Linie 2.2.1 liegt eingefroren in
// Tools\PoVGemLevels\linie-2.2.1, Bau nach dist-2.2.2.
//
// 2.2.1 (06.12.2026, Auftrag Hauptchat: Bau T geht von PoV 7.1.2 auf 7.2.1): dieselbe DLL laeuft unter PoV 7.0.2, 7.1.2 und 7.2.1.
// GemHits.DealPeriodic hat seit 7.2.0 einen 5. Parameter (Node), die 4er-Fassung fehlt -> DealPeriodicOf nimmt beide (sonst
// fehlte unter 7.2.x Living Pyre ganz). Linie 2.2.0 liegt eingefroren in Tools\PoVGemLevels\linie-2.2.0, Bau nach dist-2.2.1.
//
// 2.2.0 (05.12.2026, Wunsch des Nutzers ueber den Hauptchat: neun Skill-Gems nach Namen, Wirkung frei): Angriffe Mjoelnir (Keulen)
// und Bjoern's Ironfist (Faeuste) als PoV-Techniken, Zauber Odin's Wrath, Black Hole, Freya's Touch, Astrid's Lead (Movement),
// Trigger Ragnar's Destiny, Flueche Doom und Damnation (PoVGemLevels.Gems22.cs, Docs\SkillGems-2.2-Entwurf.md). Je Ausloesung
// eine Zeile "[Gem-Diag]". Linie 2.1.3 liegt eingefroren in Tools\PoVGemLevels\linie-2.1.3, Bau nach dist-2.2.
//
// 2.1.0 (05.12.2026, Entscheidung des Nutzers ueber den Hauptchat: "Alle wie Entwurf"): Die 16 Waffen von Magic_Supremacy
// verleihen Skill-Gems wie PoVs Staebe: 6 haengen an PoV-Zaubern, 10 bekommen eigene Gems mit Sonderwirkung; Crystaldraw mit
// Zieh-Salve, Prime Monolith und Thundersurge als Einzelschuss (PoVGemLevels.MsStaves.cs, DocsMS-Staebe-Bau-2.1.md).
// Linie 2.0.12 (Bau S, ohne Staebe) liegt eingefroren in ToolsPoVGemLevelsinie-2.0.12.
//
// 2.0.12 (05.12.2026, Wunsch des Nutzers aus dem Live-Spiel, Auftrag Hauptchat): Ein Angriff mit mehreren Projektilen kostet
// Ausdauer und Eitr nur einmal. PoVs ProjectileMods.VolleyResources zog je Zusatz-Projektil noch einmal die Angriffskosten ab,
// MeadJarl.Release je Zusatz-Wurf (Details und Config "11 - Projectiles" in PoVGemLevels.Volley.cs).
//
// 2.0.11 (05.12.2026, Wunsch des Nutzers aus dem Live-Spiel, Auftrag Hauptchat): Unsere Tooltip-Zeile mit allen passenden Supports
// heisst jetzt "Compatible supports (n)" (neuer Schluessel gem.prop.compatible-supports) statt "Supported by (n)". PoVs eigene
// Zeile "Supported by" unter "Working" (gem.ui.supported) zeigt die Supports, die in der Reihe stecken; der gleiche Name verwirrte.
// Liste und Logik unveraendert.
//
// 2.0.10 (05.12.2026, Wunsch des Nutzers nach Spieltest 4, Auftrag Hauptchat): Der Tooltip eines gesteckten, wirkenden Gems
// zeigt den Wert, der gerade wirkt, mit Supports der Reihe und Baum/Ausruestung: im Text "(now X)" hinter jedem betroffenen
// Wert, darunter die Herkunft. Eine Quelle der Wahrheit: Wirkung und Anzeige rufen dieselben Funktionen (AuraNow/ZoneNow fuer
// eigene Auren, FxNow fuer eigene Effekte, PoVs Formel P x GemAuras.Strength fuer PoVs Rune/Endurance/Renewal/Poison-Aura,
// per IL-Test gegen PoVs Pulse geprueft). Siehe PoVGemLevels.Now.cs.
//
// 2.0.9 (05.12.2026, Spieltest 2.0.8, Auftrag Hauptchat):
// - Suchfeld des Schleiffensters: solange es den Fokus hat, wirkt keine Spieltaste (Ursache "I schliesst das Inventar":
//   AdventureBackpacks "Open Backpack = I" kennt als Texteingabe nur TextInput.IsVisible). Esc/Enter wie PoVs Suchfeld
//   (PoVGemLevels.CutKeys.cs).
// - Mit SeneaL UI: SeneaLs Item-Tooltip an Kacheln und Heben-Knoepfen, Kacheln als SeneaL-Slot; ohne SeneaL PoVs Tooltip und
//   Kachel (PoVGemLevels.CutSenTip.cs, nur Reflection).
//
// 2.0.8 (05.12.2026, Spieltest und Screenshot-Sonde, Auftrag Hauptchat):
// - Das Schleiffenster liegt, solange es offen ist, ueber dem Chat-Panel von Clans (bei offenem Inventar sichtbar und klickfest),
//   per Sortierung statt Position (PoVGemLevels.CutWindow.cs).
// - Mit SeneaL API + Theme in SeneaL-Optik, sonst PoVs Holz; nur Reflection, keine Abhaengigkeit (PoVGemLevels.CutSkin.cs).
// - Swift Steel / Swift Fury wachsen mit dem Rang: PoVs GemCatalog.Value hielt "speed" fest (rankFree), jetzt GemDef.Grows.
//   Swift Steel: nur der Tooltip war falsch (Aura-Puls skaliert ueber GemAuras.Strength); Swift Fury: Tooltip und Wirkung.
//
// 2.0.7 (05.12.2026, Wunsch des Nutzers): ein "Uncut Gem" statt vier Rohstein-Sorten (Altbestand wird umgewandelt, gleiche
// Drop-Summe, PoVGemLevels.Uncut.cs) und ein neues Schleiffenster mit Kategorien, Suche, Element-Leiste und Seiten statt Scrollen,
// auch statt der SeneaL-Liste (PoVGemLevels.CutWindow.cs). PoVs Schneide-Logik bleibt (GemCut.Cut/Raise, PoVs Kandidatenliste).
//
// 2.0.6 (Spieltest 04.12.2026, Nutzer: "mit dem Bogen (der auch ein Staff ist) funktioniert zwar die animation aber nicht der
//   damage ... uebergreifend fuer alle Staffs fixen"): PoVs Spell-Gems mit "Takes from the weapon" behalten die passenden Arten,
//   der uebrige Waffenschaden zaehlt als Art des Gems, wo PoV den Spell ausloest (SpellGems.Base). Texte und Tooltip-Zeile
//   angepasst, Config "9 - Spell gems / Other weapon damage counts" (synchron). Details in PoVGemLevels.Spells.cs.
//
// 2.0.5 (Entscheidung des Nutzers 04.12.2026: "aehnlich zum neuen PoV-System"):
//   - Gems mit Hoechstrang 5 (Auren, Supports, Trigger) wie PoVs Skill-Gems: Kill-XP bis Level 15 (Config "Max XP level",
//     neuer Schluessel, bisher "Max level" = 20), dazu PoVs "+Gem-Level" aus dem Baum (Stat GemLevel ueber GemLevels.ChipsOf),
//     hoechstens +5 (2.4.0: ohne Deckel, wie PoV 7.4.0). Baum-Level kosten keine Kapazitaet. Tempered Facet hebt das XP-Hoechstlevel weiter um 5.
//   - Schneide-Tabelle: Gems mit klarem PoV-Gegenstueck auf dessen Stufe aus PoVs cutLevels (Liste an CutLevels).
//   - Config-Text "Cut levels": aus = sofort (stand falsch "ab Level 3").
//
// 2.0.4 (Entscheidungen des Nutzers 04.12.2026 zu den Dopplungen mit PoV 7; nur diese Linie, 1.6.x bleibt):
//   - Tailwind: +15 % Projektiltempo statt 10 % weniger Lauf-Ausdauer (Abstand zu Wind at Heel).
//   - Anzeigenamen War Cry (bis 2.0.3 Raven's Cry) und Death Mark (bis 2.0.3 Raven's Mark); Ids unveraendert.
//   - Thunder Circle laesst nasse Gegner aus, wenn der Traeger PoVs Will of Thunder hat.
//   - Skyfall Hammer: halb Wucht, halb Blitz, Gegner ausser Bossen taumeln (Abstand zu Comet).
//   - Bog Breath: Gift auf ein Ziel (0,6 x Waffen-Grundschaden) statt Giftwolke (Abstand zu Mire Bloom).
//   - Hail of Shafts: keine Kopien aus Pfeilen von PoVs Arrow Rain.
//
// 2.0.3 (Entscheidungen des Nutzers 04.12.2026, gleich in 1.6.3):
//   - Wraith Stars und Phantom Bows bauen ihren Treffer wie PoVs eigene Geschosse (GemCast.Build, projectile): Baum-Schaden
//     und Baum-Krit wirken jetzt (bis 2.0.2 GemCast.Copy ohne Baum-Werte).
//   - Fenrir's Pup: Biss x Minion-Schaden des Spielers (wie PoVs Stab-Minions); Diagnose im Log, wenn der Ruf nicht klappt.
//   - Einherjar Blades ohne Tag Spirit.
// 2.0.2 (Wuensche des Nutzers 04.12.2026, gleich in 1.6.2 fuer PoV 6.0.16, Quelle linie-1.6):
//   - Nachlegen: Jede Ausloesung von Einherjar Blades bzw. Phantom Bows, waehrend welche aktiv sind, bringt die normale
//     Anzahl dazu (ohne Ruhezeit) bis zur Obergrenze (Config "limit": 10 Schwerter +Thousand Edges, 5 Boegen).
//   - Schwerter greifen schneller an (Zeiten in PoVGemLevels.Ghosts.cs, BladeFirst ... BladeReturn).
// 2.0.1 (nie eingespielt, in 2.0.2 enthalten; Fehlermeldung des Nutzers 04.12.2026): Einherjar Blades treffen mit den
//   Schadensarten der Waffe (Anteil am Waffen-Grundschaden wie Wraith Stars und Phantom Bows) statt mit reinem Geistschaden.
//
// 2.0.0 (Port auf PoV 7.0.1, Entscheidung des Nutzers 04.12.2026, Docs\PoV7-Update.md): nur noch PoV 7. Auf PoV 6.0.16
//   meldet sich die DLL ab (dort bleibt die eingefrorene 1.6.x). Kein Gem gestrichen, keine Id geaendert.
//   - Anmelden: PoVs oeffentliche Mod-API (Valheiman.Api.Gems.Register) verlangt Ids mit Punkt ("mod.gem"); unsere Ids
//     "senf-..." sind auf Items und Boards gespeichert und bleiben. Deshalb der Weg, den die API selbst nimmt:
//     GemCatalog.Register(GemDef, out why) (Liste, Nachschlage-Tabellen, Knobs, Items, Waffen-Zuordnung). Kein Austausch
//     von GemCatalog.All mehr (ist jetzt eine Liste), kein Neubau fremder Leser.
//   - Schneiden nach Charakterlevel (GemDef.Level, PoVs Biom-Leiter 3 ... 125) statt Boss; Kategorien ueber Rolle und Tags.
//   - Trigger auf PoVs Energie (gain/energy/cooldown, eigene Ereignisse ueber TriggerEvent.Custom), On Spell Cast gedeckelt.
//   - Geister-Gems ueber PoVs aetherisches System (Valheiman.Api.Projectiles), Tag Ethereal.
//   - Gem-Level nur fuer Gems mit Hoechstrang 5 (Trigger, Supports, Auren); Effekte haben in PoV 7 eigene Raenge bis 15.
//
// 1.6.0 (Gem-Paket, Wunsch des Nutzers "All of them", in Stufen; Wirkung in PoVGemLevels.Pack.cs und .Effects.cs):
//   Stufe 1: Uncut Aura Gem (PT_GemUncutAura, alle Auren nur noch daraus, Drop wie der Uncut Effect Gem), neun Auren
//   (Tailwind ... Calm Waters, davon fuenf Zonen-Auren mit eigenem ZDO "senfdeckel.zones"), sieben Effekt-Supports
//   (Hair Trigger ... Afterburn), Look-Maske 64 Bit. Stufe 2: Flueche Raven's Mark, Thirsting Wound, Hel's Grasp (PoVs
//   Fluch-Pfad), Effekte Skyfall Hammer, Bog Breath, Fenrir's Pup (Wolf-Klon Senf_FenrirPup), Raven's Cry, Rune Ward,
//   Blood Draught, Eitr Siphon, Swift Fury (Prefix auf GemRuntime.Run), Aura-Supports Quiet Mind (weniger Reserve) und
//   Tempered Facet (Hoechstlevel verbundener Auren +5, Level-Stand bleibt gespeichert). Stufe 3 (PoVGemLevels.Triggers.cs):
//   elf Trigger (On Kill ... Battle Rhythm) als eigene Ereignisse 101-111 fuer PoVs GemRuntime.Fire; Kills, Taumeln und
//   Schleichangriffe beim Besitzer des Gegners, per RPC "senfdeckel_GemEvent" zum Angreifer. Stufe 4
//   (PoVGemLevels.Effects4.cs): Ymir's Rift (Riss mit Wuchtschaden und Taumeln) und Hail of Shafts (Schuss-Kopien von oben
//   ueber PoVs GemRuntime.Shoot).
// 1.5.0 (Wuensche des Nutzers): (1) Level-Deckel durch die Kapazitaet: jeder Gem hat einen Level-Stand (Spielerdaten
//   "senfdeckel.gemgrant", am Item gleicher Schluessel); Level = min(XP-Level, Stand). Der Stand steigt nur, wenn PoVs eigene
//   Board-Rechnung (GemPlayer.ResolveNow, wie in GemPlayer.Validate) danach nicht ueber der Kapazitaet liegt. XP sammeln
//   weiter bis zum XP-Hoechstlevel; wird Kapazitaet frei, steigt der Gem nach (Update, hoechstens alle 2 s). Gems ohne Stand
//   (vor 1.5.0) behalten ihr XP-Level. (2) Azure Expanse bis Level 200 (Raenge 40/80/120/160/200), einmalige Config-Anpassung
//   100 -> 200 mit lokalem Marker "9 - Intern / Config version". (3) Living Pyre zeigt im Tooltip Schaden je Sekunde nach
//   Schadensart, Krit und Selbstschaden, gerechnet wie der echte Puls (FireBasePerSec, FireScaled, FireCrit).
// 1.4.2: Config-Sync ueber Jotunn (Wunsch des Nutzers: "die eitr konfig soll server synced sein"). Alle spielrelevanten
//   Eintraege tragen Jotunns ConfigurationManagerAttributes { IsAdminOnly = true }: Eitr-Reserve (33 Auren + 3 Support-
//   Aufschlaege, neu als Config statt fester PoV-Tunables), Freischaltung, Kapazitaets-Gem, Gem-Level. Der Server schickt sie
//   beim Verbinden und bei jeder Aenderung (Admin im Spiel, oder Config-Datei auf dem Dedicated Server geaendert: Watcher ->
//   Config.Reload -> Jotunn sendet). Ohne Server gelten die lokalen Werte; Jotunn stellt sie beim Trennen wieder her und
//   schreibt nur lokale Werte auf die Platte. Freischaltung und Support-Aufschlaege wirken nach einem Sync sofort (BossKey
//   und Tunables-Knob werden neu gesetzt). Lokal bleiben nur Anzeigename des Kapazitaets-Gems und Level-up-Meldungen.
// 1.4.1: Alle Gem-Auren reservieren festes Eitr (25 oder 50) statt eines Anteils am maximalen Eitr, auch PoVs neun eigene
//   (Wunsch des Nutzers; Tabelle Reserves, je Aura in der Config "4 - Eitr reserve"). Postfix auf GemBoard.ReserveOf ersetzt
//   PoVs Anteil durch den festen Wert, PoVs Support-Zuschlaege, CostMore und Effizienz bleiben. Die Supports Kindled Will,
//   Far Reach und Battle Hymn kosten feste +10/+5/+5 Eitr je Verbindung (Rang 5: 8/4/4) statt +50/+25/+25 % CostMore.
//   Postfix auf GemText.Properties: Tooltip-Zeile "Eitr reserve" zeigt den festen Wert.
// 1.4.0: Teil 6. Sechzehn weitere Auren (Uncut Effect Gem, nach Eikthyr), jede auf genau einem vorhandenen PoV-Stat, ggf.
//   ueber PoV-Subjects eingeschraenkt (Mod.Over_): Traglast, Angriffstempo, Slam-Flaeche, alle Attribute, Feuer/Kaelte/Blitz/
//   Geist/Gift/Wucht/Hieb/Stich-Schaden, Blockkraft, Wut-Wirkung, DoT-Multiplikator, Onslaught-Wirkung. Auren koennen mehrere
//   Stats tragen (AuraSpec.P/M); Hawk's Eye gibt jetzt auch kritischen Schaden. Mist Step nutzt EvasionRatingPct direkt
//   (PoVs Decode machte aus DodgeChance 0,06 ohnehin EvasionRatingPct 0,12; Tooltip zeigte den halben Wert).
//   Jede Aura hat einen eigenen Look (LookSpec: PoV-Grundlook, Farbe, Zusatzpartikel), Icons aus Tools\PoVIconForge.
// 1.3.0: Teil 5. Feuer-Aura "Living Pyre" (senf-pyre-aura, Vorbild PoEs Righteous Fire): Feuerschaden pro Sekunde an Feinden
//   im Radius nach max. Leben und max. Energy Shield, mehr je Intelligenz, kann kritisch treffen (PoV-Krit), Traeger verliert
//   10 % max. Leben pro Sekunde, nie unter 1 Leben, ES unberuehrt. Dazu eigene Aura-Optik fuer alle 8 Auren: umgefaerbte
//   Klone von PoVs AuraLooks-Looks, gezeichnet mit PoVs AuraLooks.Update, Sync ueber eigene ZDO-Schluessel; fehlt etwas,
//   zeigen die Auren wie bis 1.2.3 einen PoV-Ring.
// 1.2.3: Alle neuen Gems (Kapazitaets-Gem, 7 Auren, 4 Aura-Supports) nach Eikthyr schleifbar (Wunsch des Nutzers).
//   Neue Option "0 - Unlock / Unlock all after Eikthyr" (Standard an) uebersteuert "Unlock after The Elder" und "Boss unlocks".
// 1.2.2: Fix fuer den Absturz beim Oeffnen eines Uncut Gems (ArrayTypeMismatchException in GemCutWindow.Fill).
//   GemCatalog.All ist static readonly. Mono (Boehm-GC) baut bei ldsfld auf so ein Feld die Adresse des Arrays fest in
//   den JIT-Code ein. Code, der vor dem Austausch kompiliert wurde (z. B. die Harmony-DMD von Fill, die SeneaL PoV Bridge
//   vor uns patcht), las danach das alte, schon freigegebene Array. Jetzt: altes Array bleibt in keepAlive, und alle
//   Leser von GemCatalog.All (PoV und Mods, die PoV referenzieren; ohne .cctor und SelfTest) bekommen nach dem Austausch
//   einen leeren Transpiler, damit Harmony sie mit dem neuen Array neu baut.
// Teil 4, Aura-Supports (1.2.0): Kindled Will (+Wirkung), Far Reach (+Radius), Lingering Echo (Buff haelt nach dem
//   Verlassen des Radius nach), Battle Hymn (+Bewegungstempo), je mit Nachteil (PoV-"Drawback", wird mit dem Rang
//   schwaecher). Aus dem Uncut Support Gem schleifbar, Kapazitaet 1 je unterstuetzter Aura. Wirkung ueber SupportOn
//   (Postfix: EffectInc, AreaInc; Eitr-Aufschlag seit 1.4.1 fest in ReserveOf) und einen Prefix auf GemAuras.Buff (Haltezeit, zusaetzlicher Mod).
//   Lingering Echo und Battle Hymn passen nur an Buff-Auren (Postfix auf GemBoard.Supports).
// Teil 3, Auren (1.1.0): sieben Aura-Gems wie Warm Hearth (Rolle Aura, Kapazitaet 3, Radius 8 m, aus dem Uncut Effect
//   Gem schleifbar, seit 1.2.3 alle nach Eikthyr, vorher je nach Aura nach einem Boss). Wirkung ueber PoVs eigenen Weg: Postfix auf GemAuras.Pulse ruft
//   GemAuras.Buff(me, node, Radius, hold, Mod[]) fuer Bearer und Verbuendete. Werte als PoV-Tunables ("gem.<id>.<param>"),
//   Rang und Supports ueber GemAuras.Strength/Radius. Reserve bis 1.4.0: Leben/Ausdauer/Eitr fest 25 Eitr, die anderen
//   25 % des maximalen Eitr; seit 1.4.1 alle fest (siehe oben). Eigene Icons (ab 1.2.1 gerendert mit Tools\PoVIconForge\Make-Icons.ps1)
//   per Prefix auf GemArt.Art.
//
// 2.0.0: Teil 1 entfaellt. Der Kapazitaets-Gem ist entfernt (Entscheidung des Nutzers 04.12.2026); bis 1.6.x galt:
// Teil 1, Kapazitaets-Gem: Support-Gem "senf-capacity" (Item PT_Gem_senf_capacity), seit 1.2.0 aus dem Uncut Effect Gem
//   schleifbar (seit 1.2.3 nach Eikthyr, vorher nach The Elder) statt gecraftet. Er kostet 0 Kapazitaet, levelt durch Kills und gibt je Level +1
//   Board-Kapazitaet (Postfix auf GemPlayer.Capacity). Der Rang legt das Hoechstlevel fest (Rang 1 = 20 ... Rang 5 = 100).
//   Nur einer passt aufs Board (Postfix auf GemPlayer.Validate).
// Teil 2, Gem-Level: Gems auf Rang 5 leveln durch Kills weiter bis Level 20. Je Level +10 % Grundwert (wie die Raenge),
//   die Kapazitaetskosten steigen linear (Level 20 = x3). Nachteile, Anzahlen und Abklingzeiten bleiben auf Rang 5.
//   (Stand 1.x. Seit 2.0.5 XP-Level bis 15 plus Bonus aus dem Baum, seit 2.4.0 ohne Deckel: siehe WorkingLevel.)
//
// Technik (mit Mono.Cecil in PoV 6.0.16 geprueft, Notizen in Docs\Zusatzmods.md):
// - PoV klemmt GemInstance.Rank ueberall auf 1..5. Die Level liegen deshalb getrennt: Player.m_customData
//   "senfdeckel.gemlevels" (Iid=XP), dazu eine Kopie im Gem-Item ("senfdeckel.gemxp"), damit Level beim Tauschen mitgehen.
// - Werte: in den Methoden, die den Rang in Werte umrechnen, wird "ldfld GemInstance::Rank" durch EffRank ersetzt
//   (Level statt 5); GemCatalog.Rank bekommt fuer Rang > 5 einen Prefix. Kosten: das einzige "stfld Node::Capacity" in
//   GemBoard.Resolve laeuft ueber SetCap.
// - Kill-Erfahrung: Postfix auf PassiveTree.XpSources.Award (PoVs eigene Gutschrift beim Spieler, auch wenn der Server
//   die Kreatur besitzt); gezaehlt wird nur, wenn PoV den Kill wirklich gutgeschrieben hat (XpSources.LastCredited).
// Path of Valheiman wird nur per Reflection angesprochen. Fehlt etwas nach einem Update, bleibt das Plugin aus.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\PoVGemLevels\Build-PoVGemLevels.ps1
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(PovGuid, BepInDependency.DependencyFlags.HardDependency)]
    // 1.4.2: Jotunn synchronisiert Admin-only-Eintraege nur fuer Plugins, die von Jotunn abhaengen (BepInExUtils.GetDependentPlugins).
    // Ohne NetworkCompatibility-Attribut stuft Jotunn das Plugin als NotEnforced ein: keine Versionspruefung beim Verbinden.
    [BepInDependency(JotunnGuid, BepInDependency.DependencyFlags.HardDependency)]
    public partial class PoVGemLevelsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.povgemlevels"; // bleibt, damit nie zwei Fassungen zugleich laden
        public const string PluginName = "PoV Gem Extensions";
        public const string PluginVersion = "2.4.5";
        const string PovGuid = "treextr.pathofvalheiman";
        const string JotunnGuid = "com.jotunn.jotunn";

        // 2.0.0: Kapazitaets-Gem "senf-capacity" entfernt (Entscheidung des Nutzers 04.12.2026)
        const string SaveKey = "senfdeckel.gemlevels";
        const string ItemXpKey = "senfdeckel.gemxp";
        const string GrantKey = "senfdeckel.gemgrant"; // 1.5.0: erreichter Level-Stand je Gem (Spieler) bzw. am Item
        const string IidKey = "pt.gem.iid";
        const string UncutEffect = "PT_GemUncutEffect";
        const int MaxRank = 5;
        const int StateWorking = 0;
        const int StateIdle = 1;
        const float PovRankStep = 0.1f; // GemCatalog.RankStep (Konstante in PoV 6.0.16)

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static ManualLogSource log;

        // Konfiguration
        static ConfigEntry<bool> cfgCutLevels; // 2.0.0: Schneiden nach Charakterlevel (PoV 7) statt Boss
        static ConfigEntry<bool> cfgGemOn;
        static ConfigEntry<int> cfgGemMax;
        static ConfigEntry<float> cfgGemStrength;
        static ConfigEntry<float> cfgGemCost;
        static ConfigEntry<float> cfgGemXp;
        static ConfigEntry<bool> cfgMessages;

        // Teil 3: die neuen Auren (Werte fuer Rang 1, PoV rechnet Rang und Supports selbst dazu)
        // Eine Aura: Werte (Params, steigen mit Rang/Level) und Mods (PoV-Stat, Wert aus einem Param, optional nur fuer ein
        // PoV-Subject wie "Fire" oder "Slam" = Mod.Over_). PoVs Buff-Payload (GemAuras.Encode/Decode) traegt Subjects mit.
        sealed class AuraSpec
        {
            public readonly string Id, Name, Text, Glyph, Flavor, BossKey, BossName, Look;
            public readonly List<string> Params = new List<string>();
            public readonly List<float> Values = new List<float>();
            public readonly List<bool> Pcts = new List<bool>();
            public readonly List<string> ModStats = new List<string>();
            public readonly List<int> ModParams = new List<int>();
            public readonly List<int> ModOvers = new List<int>(); // PoV-Subject, -1 = ohne
            public readonly List<bool> ModNegs = new List<bool>(); // 1.6.0: Wert negativ (z. B. weniger Laufkosten)
            public object[] StatValues;
            public Array[] OverValues;
            public bool Works;
            public long Tags = 516;               // 1.6.0: PoV-Tags (Standard BuffAura | Area wie Rune Veil); 2.0.0: long (PoV 7)
            public ZoneKind Zone = ZoneKind.None; // 1.6.0: Zonen-Aura mit eigener Wirkung (siehe PoVGemLevels.Pack.cs)

            // Bis 1.3.0: ein Wert, ein Stat, Text "+{param} what"
            public AuraSpec(string id, string name, string stat, string param, float value, string what,
                            string bossKey, string bossName, string look, string glyph, string flavor)
                : this(id, name, "The bearer and allies within {radius} m have +{" + param + "} " + what + ".",
                       bossKey, bossName, look, glyph, flavor)
            {
                P(param, value, true);
                M(stat, param, -1);
            }

            public AuraSpec(string id, string name, string text, string bossKey, string bossName, string look,
                            string glyph, string flavor)
            {
                Id = id; Name = name; Text = text;
                BossKey = bossKey; BossName = bossName; Look = look; Glyph = glyph; Flavor = flavor;
            }

            public AuraSpec P(string param, float value, bool pct) { Params.Add(param); Values.Add(value); Pcts.Add(pct); return this; }
            public AuraSpec M(string stat, string param, int over) { ModStats.Add(stat); ModParams.Add(Params.IndexOf(param)); ModOvers.Add(over); ModNegs.Add(false); return this; }
            public AuraSpec MN(string stat, string param) { M(stat, param, -1); ModNegs[ModNegs.Count - 1] = true; return this; }
            public readonly List<string> Grows = new List<string>(); // 2.0.8: Werte, die trotz PoVs rankFree-Namen wachsen
            public AuraSpec G(string param) { Grows.Add(param); return this; }
            public AuraSpec T(long tags) { Tags = tags; return this; }
            public AuraSpec Z(ZoneKind zone) { Zone = zone; return this; }
        }

        // Neue Auren ab 1.4.0: Text "+{param} what", Werte nach PoVs Baum (kleiner Knoten / Notable, Stand PoV 6.0.16)
        static AuraSpec Aura(string id, string name, string what, string param, float value, bool pct, string stat, int over,
                             string glyph, string flavor)
        {
            return new AuraSpec(id, name, "The bearer and allies within {radius} m have +{" + param + "} " + what + ".",
                                "defeated_eikthyr", "Eikthyr", "rune-aura", glyph, flavor).P(param, value, pct).M(stat, param, over);
        }

        // PoV-Subjects (Stand 6.0.16): Schadensarten wie DamageModel.SubjectOf, Slam wie die Baum-Knoten fuer Slam-Flaeche
        const int SubjFire = 46, SubjFrost = 47, SubjLightning = 48, SubjPoison = 49, SubjSpirit = 50, SubjSlash = 119,
                  SubjPierce = 120, SubjBlunt = 121, SubjSlam = 160, SubjOfHealth = 115; // OfHealth: Leech "as health" (1.6.0)

        static readonly AuraSpec[] Auras =
        {
            new AuraSpec("senf-stamina-aura", "Second Wind", "MaxStaminaPct", "stamina", 0.10f, "maximum stamina",
                         "defeated_eikthyr", "Eikthyr", "endurance-aura", "v2:movement", "Breath that does not run out."),
            new AuraSpec("senf-life-aura", "Oaken Heart", "MaxHealthPct", "life", 0.08f, "maximum health",
                         "defeated_gdking", "The Elder", "renewal-aura", "v2:healing", "Slow to grow, slow to fall."),
            new AuraSpec("senf-armour-aura", "Iron Bulwark", "ArmorPct", "armour", 0.20f, "armour",
                         "defeated_bonemass", "Bonemass", "endurance-aura", "v2:armour", "Every blow finds iron."),
            new AuraSpec("senf-elemental-aura", "Prism Ward", "ElementalResistPct", "resist", 0.10f, "elemental resistance",
                         "defeated_dragon", "Moder", "rune-aura", "v2:elemental", "Fire, frost and storm, split apart."),
            // 1.4.0: PoV rechnet DodgeChance beim Buff-Decode in EvasionRatingPct x2 um (0,06 -> 0,12); jetzt direkt, gleiche Wirkung,
            // der Tooltip zeigt den echten Wert
            new AuraSpec("senf-evasion-aura", "Mist Step", "EvasionRatingPct", "evasion", 0.12f, "evasion rating",
                         "defeated_goblinking", "Yagluth", "rune-aura", "v2:movement", "Where the blade falls, there is only mist."),
            new AuraSpec("senf-eitr-aura", "Wellspring", "MaxEitrPct", "eitr", 0.10f, "maximum eitr",
                         "defeated_queen", "The Queen", "rune-aura", "v2:spirit", "The well beneath the roots runs deep."),
            // 1.4.0: Hawk's Eye gibt zusaetzlich kritischen Schaden (CritDamagePct, addiert sich zum Krit-Multiplikator 1,5)
            new AuraSpec("senf-crit-aura", "Hawk's Eye",
                         "The bearer and allies within {radius} m have +{crit} critical strike chance and +{critdmg} critical damage.",
                         "defeated_fader", "Fader", "endurance-aura", "v2:crit", "One look, one weak spot.")
                .P("crit", 0.03f, true).P("critdmg", 0.15f, true).M("CritChance", "crit", -1).M("CritDamagePct", "critdmg", -1),

            // 1.4.0: sechzehn weitere Auren
            Aura("senf-carry-aura", "Broad Shoulders", "carry weight", "carry", 60f, false, "CarryWeightFlat", -1, "v2:steadfast",
                 "What the shield-wall carries, no one carries alone."),
            // 2.3.2 (Nutzer 06.12.2026: "soll attack und casting speed geben"): derselbe Wert zusaetzlich als Zaubertempo. PoV zaehlt
            // fuer Staebe CastSpeedPct statt AttackSpeedPct (WeaponAffixes.SpeedBonus), je Waffe wirkt also genau einer der beiden.
            Aura("senf-haste-aura", "Swift Steel", "attack and cast speed", "speed", 0.08f, true, "AttackSpeedPct", -1, "v2:strikes",
                 "The second strike lands before the first is felt.").M("CastSpeedPct", "speed", -1).G("speed"), // 2.0.8: Tooltip wie die Wirkung (Rang 5 = x1,4)
            Aura("senf-slam-aura", "Groundbreaker", "increased area of effect of slams", "slam", 0.2f, true, "AreaPct", SubjSlam, "v2:area",
                 "The earth remembers every blow."),
            new AuraSpec("senf-attr-aura", "Threefold Gift",
                         "The bearer and allies within {radius} m have +{attributes} to Strength, Dexterity and Intelligence.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:auras", "Body, hand and mind, each a little more.")
                .P("attributes", 8f, false).M("AttrStrength", "attributes", -1).M("AttrDexterity", "attributes", -1).M("AttrIntelligence", "attributes", -1),
            Aura("senf-fire-aura", "Forge Breath", "increased fire damage", "fire", 0.15f, true, "DamagePct", SubjFire, "v2:fire",
                 "The forge never sleeps."),
            Aura("senf-cold-aura", "Rime Breath", "increased frost damage", "cold", 0.15f, true, "DamagePct", SubjFrost, "v2:cold",
                 "Every exhale hangs in the air."),
            Aura("senf-lightning-aura", "Thunderhead", "increased lightning damage", "lightning", 0.15f, true, "DamagePct", SubjLightning, "v2:shock",
                 "The sky leans closer to listen."),
            Aura("senf-spirit-aura", "Spirit Song", "increased spirit damage", "spirit", 0.15f, true, "DamagePct", SubjSpirit, "v2:spirit",
                 "The dead hum along."),
            Aura("senf-poison-aura", "Serpent's Tooth", "increased poison damage", "poison", 0.15f, true, "DamagePct", SubjPoison, "v2:poison",
                 "One bite is all it takes."),
            Aura("senf-blunt-aura", "Hammerfall", "increased blunt damage", "blunt", 0.15f, true, "DamagePct", SubjBlunt, "v2:armour-break",
                 "Bone and iron break the same way."),
            Aura("senf-slash-aura", "Keen Edge", "increased slash damage", "slash", 0.15f, true, "DamagePct", SubjSlash, "v2:bleed",
                 "Sharpened on the wind itself."),
            Aura("senf-pierce-aura", "Spearpoint", "increased pierce damage", "pierce", 0.15f, true, "DamagePct", SubjPierce, "v2:projectiles",
                 "Find the gap, and push."),
            // 2.0.0: Anzeigename neu (PoV 7 hat die Technik "Shield Wall"); Id und Config-Schluessel "Shieldwall (...)" bleiben
            Aura("senf-block-aura", BlockAuraName, "increased block power", "block", 0.15f, true, "BlockPowerPct", -1, "v2:block",
                 "Lock shields, and the line holds."),
            Aura("senf-rage-aura", "Berserker's Howl", "increased rage effect", "rage", 0.1f, true, "RageEffectPct", -1, "v2:blood",
                 "The howl comes first, the reason later."),
            Aura("senf-dot-aura", "Slow Rot", "damage over time multiplier", "dot", 0.08f, true, "DamageOverTimeMultiplier", -1,
                 "v2:general-ailments", "Patience is a weapon too."),
            Aura("senf-onslaught-aura", "Onrush", "increased onslaught power", "onslaught", 0.15f, true, "OnslaughtPowerPct", -1, "v2:movement",
                 "Do not stop. Do not look back."),

            // 1.6.0: neun weitere Auren (Vorschlaege A1-A9). Stat-Auren wie bisher ueber PoVs Buff; Zonen-Auren (Gegner, Wetter,
            // Ailments, Blitz) wirken ueber eigene Haken (PoVGemLevels.Pack.cs), der Traeger veroeffentlicht Radius und Wert im ZDO.
            // 2.0.4 (Entscheidung des Nutzers 04.12.2026): Projektiltempo statt weniger Lauf-Ausdauer, damit Tailwind sich von
            // PoVs Wind at Heel abhebt (der gibt Tempo und Lauf-Ausdauer fuer 6 s). Tag Projectile 8 dazu.
            new AuraSpec("senf-tailwind-aura", "Tailwind",
                         "The bearer and allies within {radius} m have +{move} movement speed and +{proj} projectile speed.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:movement", "The wind is always at your back.")
                .P("move", 0.08f, true).P("proj", 0.15f, true).M("MoveSpeedPct", "move", -1).M("ProjectileSpeedPct", "proj", -1)
                .T(512 | 8 | 4 | TagMovement),
            new AuraSpec("senf-feast-aura", "Blood Feast",
                         "The bearer and allies within {radius} m leech {leech} of their damage as health.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:life-leech", "Every wound feeds the hall.")
                .P("leech", 0.015f, true).M("ResourceLeechPct", "leech", SubjOfHealth),
            new AuraSpec("senf-bramble-aura", "Bramble Ward",
                         "The bearer and allies within {radius} m reflect {thorns} of the damage they take to the attacker.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:reflection", "Touch the briar, bleed for it.")
                .P("thorns", 0.20f, true).M("ThornsPct", "thorns", -1),
            new AuraSpec("senf-dread-aura", "Dread Presence",
                         "Enemies within {radius} m take {more} more physical damage.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:armour-break", "Fear softens the bravest bone.")
                .P("more", 0.08f, true).T(4).Z(ZoneKind.Dread),
            new AuraSpec("senf-winter-aura", "Fimbulwinter",
                         "Enemies within {radius} m have {slow} less movement and attack speed. Bosses: half of it.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:cold", "Three winters, and no summer between them.")
                .P("slow", 0.10f, true).T(4).Z(ZoneKind.Winter),
            new AuraSpec("senf-thunder-aura", "Thunder Circle",
                         "Every 2 s lightning strikes a random enemy within {radius} m for {share} of your weapon's base damage as lightning damage. " +
                         "With Will of Thunder, wet enemies are left to it.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:shock", "The storm picks its own targets.")
                .P("share", 0.20f, true).T(1 | 4 | 1024).Z(ZoneKind.Thunder),
            new AuraSpec("senf-hearth-aura", "Hearthfire Cloak",
                         "The bearer and allies within {radius} m do not get cold or freezing from the weather. Frost damage is not reduced.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:torch", "Carry the hearth, and winter stays outside.")
                .Z(ZoneKind.Hearth),
            new AuraSpec("senf-mead-aura", "Mead Hall Spirit",
                         "The bearer and allies within {radius} m have +{rested} Rested bonus duration.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:healing", "The warmth of the hall travels with you.")
                .P("rested", 0.5f, true).M("RestedDurationPct", "rested", -1),
            new AuraSpec("senf-calm-aura", "Calm Waters",
                         "Burning, poison, frost and shock on the bearer and allies within {radius} m end {shorter} sooner.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:general-ailments", "Still water puts out every fire.")
                .P("shorter", 0.20f, true).Z(ZoneKind.Calm),
            // 2.3.0 Stufe A (PoVGemLevels.Gems23.cs): wirkt nur beim Traeger. Tags BuffAura 512 | Cold 4096.
            new AuraSpec(MantleId, "Rime Mantle",
                         "While you stand still, you take {less} less fire and physical damage from hits. While you move, you leave cold " +
                         "ground behind for {trail} s that chills and slows enemies. Works for the bearer only.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:cold", "Frost is a patient armourer.")
                .P("less", 0.12f, true).P("trail", 2f, false).T(512 | 4096).Z(ZoneKind.Mantle),
            // >>> 2.3 Stufe B: AuraSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // 2.3.0 Stufe B (PoVGemLevels.Gems23B.cs): Herolde, wirken nur beim Traeger. Tags Damage 1 | Area 4 | Element | Kill 4194304
            // (ohne BuffAura wie Thunder Circle). "add" steht vorn: ZoneNow rechnet mit dem ersten Parameter. Der eigene "radius" ist
            // der Radius der Aura (MakeAuraDef legt dann keinen zweiten an).
            new AuraSpec(SkaldThunderId, "Thunder Skald",
                         "Your hits that deal lightning damage deal {add} of their damage as extra lightning damage. When you kill a shocked " +
                         "enemy, lightning strikes up to {targets} enemies within {radius} m of you over 3 s, each for {share} of your weapon's " +
                         "base damage as lightning damage. Works for the bearer only.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:shock", "He sings, and the sky keeps time.")
                .P("add", 0.06f, true).P("targets", 4f, false).P("share", 0.4f, true).P("radius", 10f, false)
                .T(1 | 4 | 1024 | 4194304).Z(ZoneKind.SkaldThunder),
            new AuraSpec(SkaldIceId, "Rime Skald",
                         "Your hits that deal frost damage deal {add} of their damage as extra frost damage. When you kill a chilled or frozen " +
                         "enemy, it shatters: {share} of its maximum health as frost damage to enemies within {radius} m, at most a quarter of " +
                         "their own maximum health. Bosses take half. Works for the bearer only.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:cold", "Every verse ends in breaking ice.")
                .P("add", 0.06f, true).P("share", 0.08f, true).P("radius", 4f, false)
                .T(1 | 4 | 4096 | 4194304).Z(ZoneKind.SkaldIce),
            new AuraSpec(SkaldAshId, "Ember Skald",
                         "Your hits that deal fire damage deal {add} of their damage as extra fire damage. When you kill an enemy with more " +
                         "damage than it had health left, enemies within {radius} m of it burn for 4 s, each second for {share} of that " +
                         "overkill (counted up to the enemy's maximum health; fire, poison and spirit damage of the killing hit do not count). Works for the bearer only.",
                         "defeated_eikthyr", "Eikthyr", "rune-aura", "v2:torch", "What the blow leaves over, the fire takes.")
                .P("add", 0.06f, true).P("share", 0.25f, true).P("radius", 5f, false)
                .T(1 | 4 | 2048 | 4194304).Z(ZoneKind.SkaldAsh),
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: AuraSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: AuraSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe D
        };
        static readonly Dictionary<string, AuraSpec> auraById = new Dictionary<string, AuraSpec>();
        // 2.0.0: neuer Anzeigename der Aura senf-block-aura (bis 1.6.x "Shieldwall", Name vom Nutzer gewaehlt)
        const string BlockAuraName = "Skjaldborg"; // Wahl des Nutzers 04.12.2026
        // 2.0.4: neue Anzeigenamen statt "Raven's Cry" (senf-ravens-cry) und "Raven's Mark" (senf-curse-mark), weil PoV 7 viele
        // Raben-Namen hat (Raven Storm, Raven Flight, Raven's Eye ...). Entscheidung des Nutzers 04.12.2026; Ids bleiben.
        const string WarCryName = "War Cry", DeathMarkName = "Death Mark";

        // 1.4.1 (Wunsch des Nutzers): alle Gem-Auren reservieren festes Eitr statt eines Anteils am maximalen Eitr, auch PoVs eigene.
        // 50 = starke Offensiv-Auren, 25 = Verteidigung, Werte, Nutzen. PoV-Auren nach PoVs eigener Einstufung: bisher >= 50 % -> 50,
        // sonst 25; an ihnen aendert sich nur die Reserve. Je Aura einstellbar ("4 - Eitr reserve"). PoVs feste Zuschlaege bleiben
        // (5 je Support-Verbindung, Circle of Gifts 6 je Support, Circle of Malice 10 je Fluch), ebenso Support-Kosten und Effizienz.
        sealed class ReserveRow
        {
            public readonly string Id, Name; public readonly float Eitr; public readonly bool Pov;
            public ReserveRow(string id, string name, float eitr, bool pov) { Id = id; Name = name; Eitr = eitr; Pov = pov; }
        }

        static readonly ReserveRow[] Reserves =
        {
            // PoV 6.0.16 (bisher reserve-share)
            new ReserveRow("rune-aura", "Rune Veil", 25f, true),               // 25 %
            new ReserveRow("poison-aura", "Plague Breath", 25f, true),         // 25 %
            new ReserveRow("renewal-aura", "Warm Hearth", 25f, true),          // 25 %
            new ReserveRow("endurance-aura", "Steadfast Circle", 50f, true),   // 50 %
            new ReserveRow("activate-aura", "Circle of Gifts", 50f, true),     // 50 %
            new ReserveRow("activate-air-aura", "Storm Crown", 25f, true),     // 15 %
            new ReserveRow("effect-retort", "Answering Heat", 25f, true),      // 15 %
            new ReserveRow("effect-rain", "Rain Underfoot", 25f, true),        // 15 %
            new ReserveRow("aura-curses", "Circle of Malice", 50f, true),      // 50 %
            // eigene
            new ReserveRow("senf-stamina-aura", "Second Wind", 25f, false),
            new ReserveRow("senf-life-aura", "Oaken Heart", 25f, false),
            new ReserveRow("senf-armour-aura", "Iron Bulwark", 25f, false),
            new ReserveRow("senf-elemental-aura", "Prism Ward", 25f, false),
            new ReserveRow("senf-evasion-aura", "Mist Step", 25f, false),
            new ReserveRow("senf-eitr-aura", "Wellspring", 25f, false),
            new ReserveRow("senf-carry-aura", "Broad Shoulders", 25f, false),
            new ReserveRow("senf-attr-aura", "Threefold Gift", 25f, false),
            new ReserveRow("senf-block-aura", "Shieldwall", 25f, false),
            new ReserveRow("senf-crit-aura", "Hawk's Eye", 50f, false),
            new ReserveRow("senf-haste-aura", "Swift Steel", 50f, false),
            new ReserveRow("senf-slam-aura", "Groundbreaker", 50f, false),
            new ReserveRow("senf-fire-aura", "Forge Breath", 50f, false),
            new ReserveRow("senf-cold-aura", "Rime Breath", 50f, false),
            new ReserveRow("senf-lightning-aura", "Thunderhead", 50f, false),
            new ReserveRow("senf-spirit-aura", "Spirit Song", 50f, false),
            new ReserveRow("senf-poison-aura", "Serpent's Tooth", 50f, false),
            new ReserveRow("senf-blunt-aura", "Hammerfall", 50f, false),
            new ReserveRow("senf-slash-aura", "Keen Edge", 50f, false),
            new ReserveRow("senf-pierce-aura", "Spearpoint", 50f, false),
            new ReserveRow("senf-rage-aura", "Berserker's Howl", 50f, false),
            new ReserveRow("senf-dot-aura", "Slow Rot", 50f, false),
            new ReserveRow("senf-onslaught-aura", "Onrush", 50f, false),
            new ReserveRow(FireId, FireName, 50f, false),
            // 1.6.0 (Vorschlaege A1-A9, Eitr wie angegeben)
            new ReserveRow("senf-tailwind-aura", "Tailwind", 25f, false),
            new ReserveRow("senf-feast-aura", "Blood Feast", 50f, false),
            new ReserveRow("senf-bramble-aura", "Bramble Ward", 25f, false),
            new ReserveRow("senf-dread-aura", "Dread Presence", 50f, false),
            new ReserveRow("senf-winter-aura", "Fimbulwinter", 50f, false),
            new ReserveRow("senf-thunder-aura", "Thunder Circle", 50f, false),
            new ReserveRow("senf-hearth-aura", "Hearthfire Cloak", 25f, false),
            new ReserveRow("senf-mead-aura", "Mead Hall Spirit", 25f, false),
            new ReserveRow("senf-calm-aura", "Calm Waters", 25f, false),
            new ReserveRow(MantleId, "Rime Mantle", 25f, false), // 2.3.0
            // >>> 2.3 Stufe B: ReserveRow (nur zwischen diesen zwei Zeilen einfuegen)
            new ReserveRow(SkaldThunderId, "Thunder Skald", 25f, false), // 2.3.0 Stufe B
            new ReserveRow(SkaldIceId, "Rime Skald", 25f, false),
            new ReserveRow(SkaldAshId, "Ember Skald", 25f, false),
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: ReserveRow (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: ReserveRow (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe D
        };
        static readonly Dictionary<string, ConfigEntry<float>> reserveById = new Dictionary<string, ConfigEntry<float>>();
        static readonly Dictionary<string, ConfigEntry<float>> upkeepById = new Dictionary<string, ConfigEntry<float>>(); // 1.4.2

        // Teil 4: Aura-Supports. Vorteil als Num (steigt mit dem Rang), Nachteil als PoV-Drawback (wird mit dem Rang schwaecher).
        // 1.6.0: Effekt-Supports (Vorschlaege S1-S6) fuer PoV-Effekte; Wirkung in PoVGemLevels.Pack.cs
        // 1.6.0 Stufe 2: QuietMind und Tempered (Aura-Supports, an jeder Aura; Wirkung in PoVGemLevels.Effects.cs)
        enum SupportKind { Effect, Reach, Linger, Hymn, HairTrigger, TwinEcho, NarrowFocus, KeenFacet, FrostInfusion, StormInfusion, Afterburn,
                           ThousandEdges, PhantomHost, // 1.6.0 Stufe 5: nur an Wraith Stars bzw. Phantom Bows
                           QuietMind, Tempered,
                           SplinteringBlow, TwinRavens, ThreadCutter, // 2.3.0 Stufe A: eigene Treffer-Hooks (Gems23.cs)
                           // >>> 2.3 Stufe B: SupportKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                           // <<< 2.3 Stufe B
                           // >>> 2.3 Stufe C: SupportKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                           StarkadsFury, // Gems23C.cs: eigene Passregel (Starkad23CSupportsPostfix), eigene Treffer-Hooks
                           // <<< 2.3 Stufe C
                           // >>> 2.3 Stufe D: SupportKind (Werte mit Komma am Ende) (nur zwischen diesen zwei Zeilen einfuegen)
                           // <<< 2.3 Stufe D
        }
        sealed class SupportSpec
        {
            public readonly string Id, Name, Glyph, Text, Flavor, Benefit, Drawback;
            public readonly float BenefitValue, DrawbackValue;
            public readonly bool BenefitPct;
            public readonly SupportKind Kind;
            public long Accepts = 512; // PoV-Tags, die der Support annimmt (Aura-Supports: BuffAura wie Inner Circle)
            public string Extra; // 1.6.0: weiterer Wert fuer den Text (steigt nicht mit dem Rang, PoVs rankFree)
            public float ExtraValue;
            public bool ExtraPct;
            public bool ForEffects { get { return Kind >= SupportKind.HairTrigger && Kind <= SupportKind.PhantomHost; } }
            public bool AnyAura { get { return Kind == SupportKind.QuietMind || Kind == SupportKind.Tempered; } }
            public SupportSpec(string id, string name, SupportKind kind, string benefit, float benefitValue, bool benefitPct,
                               string drawback, float drawbackValue, string glyph, string text, string flavor)
            {
                Id = id; Name = name; Kind = kind; Benefit = benefit; BenefitValue = benefitValue; BenefitPct = benefitPct;
                Drawback = drawback; DrawbackValue = drawbackValue; Glyph = glyph; Text = text; Flavor = flavor;
            }
        }

        static readonly SupportSpec[] Supports =
        {
            // 1.4.1: "upkeep" ist ein fester Eitr-Aufschlag je Verbindung (wie PoVs 5 je Support), kein Prozentaufschlag mehr
            new SupportSpec("senf-kindled-will", "Kindled Will", SupportKind.Effect, "effect", 0.25f, true, "upkeep", 10f, "v2:fire",
                            "A supported aura has {effect} increased effect, but reserves {upkeep} more eitr.", "A brighter fire burns more wood."),
            new SupportSpec("senf-far-reach", "Far Reach", SupportKind.Reach, "area", 0.5f, true, "upkeep", 5f, "v2:area",
                            "A supported aura has {area} increased radius, but reserves {upkeep} more eitr.", "The circle widens with every breath."),
            new SupportSpec("senf-lingering-echo", "Lingering Echo", SupportKind.Linger, "linger", 6f, false, "less", 0.15f, "v2:effect-duration",
                            "Buffs from a supported buff aura last {linger} s after leaving its area, but the aura has {less} less effect.",
                            "The song fades slower than the singer walks."),
            new SupportSpec("senf-battle-hymn", "Battle Hymn", SupportKind.Hymn, "move", 0.08f, true, "upkeep", 5f, "v2:movement",
                            "A supported buff aura also grants +{move} movement speed, but reserves {upkeep} more eitr. Supports only one aura.", // 2.3.2
                            "March to the beat of the horn."),
            // 1.6.0: Effekt-Supports. Accepts wie PoV: Thrifty Facet (alle Effekte mit Kosten), Damage, Area
            new SupportSpec("senf-hair-trigger", "Hair Trigger", SupportKind.HairTrigger, "faster", 0.25f, true, "cost", 0.5f, "v2:strikes",
                            "Triggers connected to a supported effect rest {faster} shorter between activations; the effect costs {cost} more eitr.", // 2.0.0: PoV 7 kostet nur Eitr
                            "Lighter than a held breath.") { Accepts = 361093 },
            new SupportSpec("senf-twin-echo", "Twin Echo", SupportKind.TwinEcho, "echo", 0.4f, true, "slower", 0.3f, "v2:echo",
                            "A supported effect strikes again 0.5 s later with {echo} of its damage; its triggers rest {slower} longer between activations.",
                            "Every blow answers twice.") { Accepts = 1 },
            new SupportSpec("senf-narrow-focus", "Narrow Focus", SupportKind.NarrowFocus, "more", 0.25f, true, "smaller", 0.3f, "v2:area",
                            "Supported areas: {more} more damage, {smaller} smaller area.", "Less room, more force.") { Accepts = 4 },
            new SupportSpec("senf-keen-facet", "Keen Facet", SupportKind.KeenFacet, "crit", 0.05f, true, "less", 0.1f, "v2:crit",
                            "Supported effects can strike critically with your critical strike chance plus {crit}; they deal {less} less damage.",
                            "A finer cut catches more light.") { Accepts = 1 },
            new SupportSpec("senf-frost-infusion", "Frost Infusion", SupportKind.FrostInfusion, null, 0f, true, null, 0f, "v2:cold",
                            "Supported effects deal all their damage as frost damage.", "Winter takes whatever you give it.") { Accepts = 1 },
            new SupportSpec("senf-storm-infusion", "Storm Infusion", SupportKind.StormInfusion, null, 0f, true, null, 0f, "v2:shock",
                            "Supported effects deal all their damage as lightning damage.", "Every blow carries the storm.") { Accepts = 1 },
            new SupportSpec("senf-afterburn", "Afterburn", SupportKind.Afterburn, "burn", 0.1f, true, "less", 0.15f, "v2:ground-burning",
                            "Supported areas leave burning ground for 3 s that deals {burn} of the hit's damage per second as fire; the hit deals {less} less damage.",
                            "The ground remembers the fire.") { Accepts = 4 },
            // 1.6.0 Stufe 5 (Wunsch des Nutzers): Anzahl-Supports nur fuer die Geisterwaffen. "extra"/"bows" stehen in PoVs
            // rankFree; die Stufen nach Rang und Level rechnet die Wirkung (PoVGemLevels.Ghosts.cs).
            new SupportSpec("senf-thousand-edges", "Thousand Edges", SupportKind.ThousandEdges, "extra", 2f, false, "less", 0.15f, "v2:additional-projectiles",
                            "Wraith Stars throws {extra} more stars (3 from rank 3, 4 from rank 5); Einherjar Blades summons 1 more blade (2 from rank 5) " +
                            "and keeps as many more at once. Each star or blade deals {less} less damage.",
                            "One edge for every doubt.") { Accepts = TagEthereal }, // 2.0.0: aetherische Gems (PoV 7), Auswahl im SupportsPostfix
            new SupportSpec("senf-phantom-host", "Phantom Host", SupportKind.PhantomHost, "bows", 1f, false, "less", 0.2f, "v2:bow",
                            "Phantom Bows summons {bows} more bow, two from rank 5, and every bow looses one more arrow per volley (at most 3); " +
                            "each arrow deals {less} less damage.", "The dead remember how to draw.") { Accepts = TagEthereal },
            // 1.6.0 Stufe 2: Zusatzwuensche des Nutzers (03.12.2026), an jeder Aura, ohne Nachteil
            new SupportSpec("senf-quiet-mind", "Quiet Mind", SupportKind.QuietMind, "less", 0.10f, true, null, 0f, "v2:mana",
                            "A supported aura reserves {less} less eitr, at most {quiet-max}. An aura never reserves less than half of its " +
                            "fixed eitr. Does not stack.", "A calm mind holds more with less.") { Extra = "quiet-max", ExtraValue = 0.4f, ExtraPct = true },
            new SupportSpec("senf-tempered-facet", "Tempered Facet", SupportKind.Tempered, null, 0f, false, null, 0f, "v2:crit",
                            "Once this support has reached its maximum level, a supported aura can grow {temper-levels} levels beyond the usual " +
                            "maximum. Does not stack. Without it the aura works at the usual maximum again; its level and experience are kept.",
                            "Heat, hammer, patience.") { Extra = "temper-levels", ExtraValue = 5f, ExtraPct = false },
            // 2.3.0 Stufe A (PoVGemLevels.Gems23.cs): Wirkung ueber eigene Treffer-Hooks, nichts in PoVs SupportMods
            new SupportSpec(SplinterId, "Splintering Blow", SupportKind.SplinteringBlow, "share", 0.6f, true, "less", 0.1f, "v2:strikes",
                            "Supported melee hits also strike other enemies within {radius} m of the target for {share} of the hit. The main " +
                            "hit deals {less} less damage.", "One blow, many wounds.")
                            { Accepts = TagMelee, Extra = "radius", ExtraValue = 2.5f, ExtraPct = false },
            new SupportSpec(RavensId, "Twin Ravens", SupportKind.TwinRavens, null, 0f, false, "less", 0.25f, "v2:additional-projectiles",
                            "When a supported projectile hits an enemy for the first time, it splits into 2 ethereal projectiles that fly on " +
                            "at 25 degrees to either side and deal {less} less damage. The split costs nothing.", "Huginn left, Muninn right.")
                            { Accepts = TagProjectile },
            new SupportSpec(CutterId, "Thread-Cutter", SupportKind.ThreadCutter, "more", 0.2f, true, null, 0f, "v2:crit",
                            "Supported hits kill enemies that fall to {cull} of their maximum health or below (7% for enemies with modifiers, " +
                            "never bosses). Against enemies below 35% health they deal {more} more damage.", "The Norns cut where they please.")
                            { Accepts = TagHit, Extra = "cull", ExtraValue = 0.1f, ExtraPct = true },
            // >>> 2.3 Stufe B: SupportSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: SupportSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // Wirkung in PoVGemLevels.Gems23C.cs (Wiederholungen als Kopien, Tempo ueber AltAttacks.AnimSpeedOf); interval und speed
            // kommen ueber StarkadNums dazu (SupportSpec kennt nur einen Extra-Wert)
            new SupportSpec(StarkadId, "Starkad's Fury", SupportKind.StarkadsFury, "share", 0.4f, true, null, 0f, "v2:attack-combo",
                            "Supported melee techniques, and the weapon's own attacks they cover, strike again by themselves {repeats} times " +
                            "after each hit, {interval} s apart, each for {share} of the hit. They also attack {speed} faster.",
                            "Eight arms had Starkad, and none of them rested.")
                            { Accepts = TagMelee, Extra = "repeats", ExtraValue = 2f, ExtraPct = false },
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: SupportSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe D
        };
        static readonly Dictionary<string, SupportSpec> supportById = new Dictionary<string, SupportSpec>();
        static readonly Dictionary<object, SupportSpec> supportByDef = new Dictionary<object, SupportSpec>();
        // PoV-Auren, die ueber GemAuras.Buff wirken (Rune Veil, Steadfast, Projektions-Aura); dazu kommen die eigenen Auren
        static readonly HashSet<string> povBuffAuras = new HashSet<string> { "rune-aura", "endurance-aura", "activate-aura" };
        static readonly Dictionary<string, string> iconKeys = new Dictionary<string, string>();
        static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

        // Teil 5 (1.3.0): Feuer-Aura nach dem Vorbild von PoEs Righteous Fire (eigener Name). Schaden wie PoVs Plague Breath
        // (GemCast.Periodic, GemRuntime.EnemiesNear, GemHits.DealPeriodic), Werte als PoV-Tunables "gem.senf-pyre-aura.<param>".
        const string FireId = "senf-pyre-aura";
        const string FireName = "Living Pyre";
        // 2.0.0: PoV 7 hat 64-Bit-Tags; Ethereal (aetherische Projektile) und Movement (Bewegung) fuer Schneidefenster und Suche
        const long TagEthereal = 67108864L, TagMovement = 8589934592L;
        const int FireTags = 1 | 4 | 2048 | 262144; // Damage | Area | Fire | Periodic (wie Plague Breath, Feuer statt Gift)
        const float FireLife = 0.3f, FireShield = 0.3f, FireIntPer10 = 0.02f, FireBurn = 0.1f, FireRadius = 6f, FireCapacity = 4f;
        static object fireDef;
        static string firePrefabId;
        static MethodInfo mDealPeriodicPatch; // 2.4.0: innerste Form von GemHits.DealPeriodic (nur als Patch-Ziel)
        static MethodInfo mCastOwn, mCastProfile, mCastScope, mPeriodic, mEnemiesNear, mDealPeriodic, mStatGet, mCritWeapon, mCritBonus,
                          mCritScale, mMarkCrit, mShieldMax, mShieldOn, mBearerOnly;
        static object intStat;

        // Eigene Aura-Optik (1.3.0): je Aura ein umgefaerbter Klon eines PoV-Looks, gezeichnet mit PoVs eigenem AuraLooks.Update.
        // Sync ueber eigene ZDO-Schluessel am Spieler (wie PoV: Maske + Radius je Look), damit alle Spieler die Optik sehen.
        // PoV-Kinds: 0 RuneVeil, 1 Plague, 2 Hearth, 3 Steadfast, 4 Gifts, 5 Crown, 6 Retort, 7 Rain, 8 Malice.
        // Extra: zusaetzliche Partikel-Schicht (Schadensarten), damit gleiche Vorlagen unterscheidbar bleiben.
        enum Extra { None, Pyre, Embers, Snow, Static, Wisps, Bubbles, Grit, Glints, Needles }
        sealed class LookSpec
        {
            public readonly string Id; public readonly int Base; public readonly Color Colour; public readonly Extra Extra; public readonly float Caps;
            public LookSpec(string id, int baseKind, float r, float g, float b, Extra extra, float caps)
            { Id = id; Base = baseKind; Colour = new Color(r, g, b); Extra = extra; Caps = caps; }
        }
        static readonly LookSpec[] Looks =
        {
            new LookSpec("senf-stamina-aura", 3, 1f, 0.84f, 0.25f, Extra.None, 1f),     // Second Wind: Ausdauer-Gelb, Staub und Boegen
            new LookSpec("senf-life-aura", 2, 0.95f, 0.2f, 0.26f, Extra.None, 1f),      // Oaken Heart: Lebens-Rot, Glut und Licht
            new LookSpec("senf-armour-aura", 3, 0.62f, 0.74f, 0.92f, Extra.None, 1f),   // Iron Bulwark: Stahlblau
            new LookSpec("senf-elemental-aura", 0, 0.8f, 0.45f, 1f, Extra.None, 1f),    // Prism Ward: Violett, Runen
            new LookSpec("senf-evasion-aura", 4, 0.72f, 0.95f, 1f, Extra.None, 1f),     // Mist Step: Nebel-Cyan, Wirbel
            new LookSpec("senf-eitr-aura", 7, 0.45f, 0.42f, 1f, Extra.None, 1f),        // Wellspring: Eitr-Blau, Wellenringe
            new LookSpec("senf-crit-aura", 5, 1f, 0.6f, 0.16f, Extra.None, 1f),         // Hawk's Eye: Bernstein, Krone ueber dem Kopf
            new LookSpec(FireId, 6, 1f, 0.42f, 0.08f, Extra.Pyre, 1f),                  // Living Pyre: Asche, Kohlen, Flammen am Koerper
            new LookSpec("senf-carry-aura", 3, 0.55f, 0.72f, 0.3f, Extra.None, 1f),     // Broad Shoulders: Oliv
            new LookSpec("senf-haste-aura", 4, 0.88f, 0.9f, 0.98f, Extra.None, 1f),     // Swift Steel: Silber, Wirbel
            new LookSpec("senf-slam-aura", 3, 0.92f, 0.45f, 0.15f, Extra.Grit, 1f),     // Groundbreaker: Rost, Staub und Splitter
            new LookSpec("senf-attr-aura", 4, 1f, 0.4f, 0.85f, Extra.None, 1f),         // Threefold Gift: Magenta
            new LookSpec("senf-fire-aura", 0, 1f, 0.38f, 0.08f, Extra.Embers, 1f),      // Forge Breath: Runen + aufsteigende Glut
            new LookSpec("senf-cold-aura", 0, 0.78f, 0.93f, 1f, Extra.Snow, 1f),        // Rime Breath: Runen + fallender Schnee
            new LookSpec("senf-lightning-aura", 0, 1f, 0.95f, 0.42f, Extra.Static, 1f), // Thunderhead: Runen + Funken am Kopf
            new LookSpec("senf-spirit-aura", 0, 0.62f, 1f, 0.8f, Extra.Wisps, 1f),      // Spirit Song: Runen + Geisterschleier
            new LookSpec("senf-poison-aura", 0, 0.55f, 0.92f, 0.15f, Extra.Bubbles, 1f),// Serpent's Tooth: Runen + Giftblasen
            new LookSpec("senf-blunt-aura", 0, 0.85f, 0.6f, 0.32f, Extra.Grit, 1f),     // Hammerfall: Bronze + Splitter
            new LookSpec("senf-slash-aura", 0, 0.86f, 0.9f, 1f, Extra.Glints, 1f),      // Keen Edge: Silber + kreisende Klingenblitze
            new LookSpec("senf-pierce-aura", 0, 1f, 0.28f, 0.38f, Extra.Needles, 1f),   // Spearpoint: Karmin + steigende Nadeln
            new LookSpec("senf-block-aura", 7, 0.95f, 0.76f, 0.35f, Extra.None, 1f),    // Skjaldborg (bis 1.6.x Shieldwall): Gold, Wellenringe
            new LookSpec("senf-rage-aura", 8, 0.85f, 0.06f, 0.08f, Extra.None, 1f),     // Berserker's Howl: Blutrot, dunkler Wirbel
            new LookSpec("senf-dot-aura", 1, 0.62f, 0.45f, 0.72f, Extra.None, 0.5f),    // Slow Rot: fahles Violett, halbe Wolke
            new LookSpec("senf-onslaught-aura", 5, 0.6f, 1f, 0.3f, Extra.None, 1f),     // Onrush: Hellgruen, Krone
            // 1.6.0 (ab hier Bit 24+, Maske in zwei ZDO-Ints)
            new LookSpec("senf-tailwind-aura", 4, 0.75f, 1f, 0.86f, Extra.None, 1f),    // Tailwind: Blassgruen, Wirbel
            new LookSpec("senf-feast-aura", 2, 0.72f, 0.04f, 0.14f, Extra.Bubbles, 1f), // Blood Feast: Dunkelrot, Glut + Blasen
            new LookSpec("senf-bramble-aura", 3, 0.42f, 0.66f, 0.18f, Extra.Needles, 1f),// Bramble Ward: Dornengruen, Nadeln
            new LookSpec("senf-dread-aura", 8, 0.42f, 0.08f, 0.52f, Extra.Wisps, 1f),   // Dread Presence: Dunkelviolett, Schleier
            new LookSpec("senf-winter-aura", 1, 0.74f, 0.9f, 1f, Extra.Snow, 1f),       // Fimbulwinter: Eiswolke + Schnee
            new LookSpec("senf-thunder-aura", 5, 0.55f, 0.74f, 1f, Extra.Static, 1f),   // Thunder Circle: Sturmblau, Krone + Funken
            new LookSpec("senf-hearth-aura", 2, 1f, 0.56f, 0.2f, Extra.Embers, 1f),     // Hearthfire Cloak: Herdorange + Glut
            new LookSpec("senf-mead-aura", 2, 1f, 0.8f, 0.34f, Extra.None, 1f),         // Mead Hall Spirit: Honiggold
            new LookSpec("senf-calm-aura", 7, 0.34f, 0.7f, 0.95f, Extra.Bubbles, 1f),   // Calm Waters: Wasserblau, Wellen + Blasen
            new LookSpec(MantleId, 3, 0.62f, 0.84f, 1f, Extra.Snow, 0.6f),              // 2.3.0 Rime Mantle: Reif-Blau, Schnee
            // >>> 2.3 Stufe B: LookSpec (nur zwischen diesen zwei Zeilen einfuegen)
            new LookSpec(SkaldThunderId, 5, 1f, 0.92f, 0.55f, Extra.Static, 0.6f),      // 2.3.0 Stufe B Thunder Skald: Blitzgelb, Krone + Funken
            new LookSpec(SkaldIceId, 7, 0.66f, 0.9f, 1f, Extra.Snow, 0.6f),             // Rime Skald: Eisblau, Wellen + Schnee
            new LookSpec(SkaldAshId, 6, 0.95f, 0.25f, 0.08f, Extra.Embers, 0.6f),       // Ember Skald: Glutrot + Glut
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: LookSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: LookSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe D
        };
        static readonly Dictionary<string, int> lookById = new Dictionary<string, int>();
        static readonly int LookMaskKey = StableHash("senfdeckel.auralook.mask");
        static readonly int LookMaskKey2 = StableHash("senfdeckel.auralook.mask2"); // 1.6.0: Looks 32-63
        static readonly int[] LookRadiusKeys = new int[Looks.Length];
        static bool looksOk, looksBuilt, looksBroken;
        static Type tLook, tLayer, tRig;
        static FieldInfo fLooksArr, fPovMaskKey, fRigLook, fRigRoot, fRigId, fRigRim, fRigSoft, fRigCore, fRigWave, fRigArcs, fRigCrown,
                         fRigJitter, fRigPs, fRigOwed, fRigLamp;
        static MethodInfo mMakeLine, mMakeParticles, mHideRim, mOffLine, mLooksTick, mPsClear;
        delegate void RigUpdateFn(object rig, Player p, bool on, float radius, bool aloft, Vector3 at, bool flat, float ground, float dt);
        delegate float GroundFn(Vector3 p, out bool flat);
        static RigUpdateFn rigUpdate;
        static GroundFn groundUnder;
        static Func<object, ZDO> charZdo; // ZDO eines Characters, null wenn ungueltig (ZNetView nicht im Quelltext: braucht sonst eine weitere Assembly)
        static Func<object, float> rigOffAt, rigMaxLife;
        static Action<object, float> rigSetAlpha, rigSetGroundY, rigSetRadius, rigSetOffAt, rigSetAloftAlpha;
        static Action<object, bool> rigSetOn, rigSetLive, rigSetHeights;
        static Action<object, int> rigSetRoll;
        static Action<object, Player> rigSetOwner;
        static object[] ownLooks;
        static Stack<object>[] rigPool;
        static int povMaskKey;
        // 2.4.4 (PoV 7.5.0): PoV legt "in der Luft" als hoechstes Bit hinter seine Aura-Arten in dieselbe ZDO-Maske (AuraLooks.AloftBit =
        // 1 << KindCount). Bis 7.4.0 neun Arten -> 512; 7.5.0 hat die zehnte Art Bulwark (Hird's Bulwark) -> 1024, und 512 heisst dort
        // "Hird's Bulwark an". GE las fest 512: mit der neuen Aura galten die eigenen Ringe als "in der Luft", beim Springen nie.
        internal static int povAloftBit = 512;
        internal static string povAloftFrom = "Vorgabe (PoV bis 7.4.0)";

        // Rein (offline getestet): das Bit aus PoV lesen. Reihenfolge: Konstante AloftBit, sonst 1 << KindCount, sonst 512.
        internal static int AloftBitOf(Type tLooks, out string from)
        {
            from = "Vorgabe (PoV bis 7.4.0)";
            try
            {
                FieldInfo f = PovField(tLooks, "AloftBit");
                if (f != null && f.FieldType == typeof(int) && f.IsStatic)
                {
                    int v = f.IsLiteral ? (int)f.GetRawConstantValue() : (int)f.GetValue(null);
                    if (v > 0 && (v & (v - 1)) == 0) { from = "AuraLooks.AloftBit"; return v; }
                }
                FieldInfo k = PovField(tLooks, "KindCount");
                if (k != null && k.FieldType == typeof(int) && k.IsStatic)
                {
                    int n = k.IsLiteral ? (int)k.GetRawConstantValue() : (int)k.GetValue(null);
                    if (n > 0 && n < 31) { from = "1 << AuraLooks.KindCount"; return 1 << n; }
                }
            }
            catch (Exception) { }
            return 512;
        }
        static readonly Dictionary<long, object> ownRigs = new Dictionary<long, object>();
        static readonly HashSet<long> liveRigs = new HashSet<long>();
        static readonly List<long> goneRigs = new List<long>();
        static readonly float[] lookWant = new float[Looks.Length], lookSent = new float[Looks.Length];
        static long lookSentMask = -1;
        static Player lookSentFor;

        // Schnelle Kopien der Konfiguration (heisse Pfade)
        static bool gemOn;
        static int gemMax;
        static float gemStrength;
        static float gemCost;
        static float[] needGem;

        // Path of Valheiman (Reflection)
        static Type tGemDef, tGemInstance, tNode, tNodeState, tTag, tStat, tMod;
        // Teil 3 (Auren); fehlen sie, bleiben nur die Auren aus
        static MethodInfo mCatA, mDefNum, mDefP, mTunOf, mSchemeGet, mOverCap, mWorking, mAuraRadius, mAuraStrength, mBuff, mPulse,
                          mLooksSet, mReserveOf, mReserveInc, mArt;
        static FieldInfo fTunById, fDefBossKey, fDefBossName, fDefParams, fDefPct, fDefName, fNodeMods, fCostMore, fKnobBase;
        static ConstructorInfo cKnob, cMod;
        static Type tSubject;
        static MethodInfo mModOver;
        // Teil 4 (Aura-Supports); fehlen sie, bleiben nur die Supports aus
        static MethodInfo mCatValue, mDefDrawback, mSupportsFn, mSupportOn;
        static FieldInfo fEffectInc, fAreaInc, fNodeSupports;
        static object moveStat;
        static bool inBuff;
        static Func<object, string> defId;
        static FieldInfo fBoardCells, fSchemeNodes, fNodeState, fNodeWhy, fPlayerState, fLastCredited;
        static FieldInfo fCatById, fCatByPrefab, fCatColours, fDefNotInDrops, fDefFlavor;
        // 2.0.0 (PoV 7): Katalog-Anmeldung, Schneide-Level, Farbe, Hoechstrang (Skill-Gems haben eigene Raenge bis 15)
        static Type tCat;
        static MethodInfo mCatRegister, mCatAllGet, mDefTopRank, mLevelsWorking, mRankOfItem;
        static FieldInfo fDefLevel, fDefTint;
        static string povApiVersion;
        static MethodInfo mCatS, mCatFind, mCatOfPrefab, mCatName, mPrefabId, mKillXp, mXpForLevel;
        static MethodInfo mInvalidate, mSchemeChanged, mResolve, mRank, mOpens;
        static MethodInfo mItemOf, mInstanceOf, mRows, mAward, mDefOf, mProperties, mLocId;
        static Func<object, int> giRank;
        static Func<object, string> giIid;
        static Func<object, object> giDef;
        static Func<object, object> nodeGem;
        static Action<object, float> setNodeCapacity;


        // Spielerdaten: Erfahrung je Gem (Iid), Level-Cache
        static readonly Dictionary<string, float> xpByIid = new Dictionary<string, float>();
        static readonly Dictionary<string, int> levelCache = new Dictionary<string, int>();
        // 1.5.0: Level-Stand je Gem. Das Level ist min(Level aus den XP, Stand); der Stand steigt nur, wenn PoVs Board-Rechnung
        // danach in die Kapazitaet passt. Fehlt ein Eintrag (Gem aus der Zeit vor 1.5.0), gilt das XP-Level als Stand.
        static readonly Dictionary<string, int> grantByIid = new Dictionary<string, int>();
        static Player loadedFor;
        static string lastRaw;
        static ZDOID lastProcessed;
        static bool inTrial, raiseCheck, capCheckOff;
        static float raiseAt;
        static MethodInfo mResolveNow, mCapOver;

        static int rankSites, rankMethods, capSites, rowSites;
        static readonly HashSet<string> warned = new HashSet<string>();
        static int registered; // 2.0.0: ueber GemCatalog.Register angemeldete Gems
        static readonly List<string> registerFailed = new List<string>();

        void Awake()
        {
            log = Logger;
            // 2.0.0: nur PoV 7. Auf PoV 6.0.16 (ohne Mod-API 1.10 und GemCatalog.Register) bleibt das Plugin ganz aus, bevor es
            // etwas anlegt oder patcht; dort gehoert die eingefrorene 1.6.x dazu.
            string tooOld = Pov7Missing();
            if (tooOld != null)
            {
                Logger.LogWarning("PoV Gem Extensions " + PluginVersion + " braucht Path of Valheiman 7 (Mod-API ab 1.10 und " +
                                  "GemCatalog.Register); gefunden: " + tooOld + ". Plugin bleibt aus. Fuer Path of Valheiman 6.0.16 " +
                                  "gehoert PoV Gem Extensions 1.6.x dazu.");
                return;
            }
            BindConfig(Config);
            string missing = ResolvePov();
            if (missing != null)
            {
                Logger.LogWarning("Path of Valheiman passt nicht zu diesem Plugin (fehlt: " + missing + "). Plugin bleibt aus. " +
                                  "Ein Kapazitaets-Gem auf dem Board wird von PoV beim Laden verworfen.");
                return;
            }
            var harmony = new Harmony(PluginGuid);
            string auraMissing = ResolveAuraMembers();
            if (auraMissing != null)
                Logger.LogWarning("Auren und Aura-Supports bleiben aus, Path of Valheiman passt nicht (fehlt: " + auraMissing + "). " +
                                  "Aura-Gems dieses Plugins auf dem Board verwirft PoV beim Laden.");
            string supportMissing = auraMissing == null ? ResolveSupportMembers() : "Auren";
            if (auraMissing == null && supportMissing != null)
                Logger.LogWarning("Aura-Supports bleiben aus, Path of Valheiman passt nicht (fehlt: " + supportMissing + ").");
            string fireMissing = auraMissing == null ? ResolveFireMembers() : "Auren";
            if (auraMissing == null && fireMissing != null)
                Logger.LogWarning("Feuer-Aura " + FireName + " bleibt aus, Path of Valheiman passt nicht (fehlt: " + fireMissing + ").");
            string lookMissing = auraMissing == null ? ResolveLookMembers() : "Auren";
            looksOk = lookMissing == null;
            if (auraMissing == null && lookMissing != null)
                Logger.LogWarning("Eigene Aura-Optik bleibt aus, die Auren zeigen PoV-Ringe wie bis 1.2.3 (fehlt: " + lookMissing + ").");
            bool gemOk = InjectGems(auraMissing == null, supportMissing == null, fireMissing == null);
            ApplyUpkeep(); // 1.4.2: Support-Aufschlaege aus der Config in PoVs Knobs (die legt InjectGems an)

            var failed = new List<string>();
            if (gemOk)
            {
                Try(failed, "GemItems.Opens", delegate { harmony.Patch(mOpens, null, Hm("OpensPostfix")); });
                Try(failed, "GemBoard.Resolve (Postfix)", delegate { harmony.Patch(mResolve, null, Hm("ResolvePostfix")); });
            }
            if (mSupportsFn == null) failed.Add("GemBoard.Supports fehlt");
            else if (gemOk || supportByDef.Count > 0)
                Try(failed, "GemBoard.Supports", delegate { harmony.Patch(mSupportsFn, null, Hm("SupportsPostfix")); });
            Try(failed, "GemBoard.Resolve (Kosten)", delegate { harmony.Patch(mResolve, null, null, Hm("ResolveTranspiler")); });
            if (capSites != 1) failed.Add("GemBoard.Resolve: " + capSites + " statt 1 Kostenstelle");
            Try(failed, "GemCatalog.Rank", delegate { harmony.Patch(mRank, Hm("RankPrefix")); });
            // 2.4.2: Klemme gegen das Kippen ueber Level 30 (PoVs Kostensenkung "cheaper"; ValueClampPostfix)
            if (mCatValue == null) failed.Add("GemCatalog.Value fehlt (Kostensenkung ueber Level 30 ohne Klemme)");
            else Try(failed, "GemCatalog.Value (Klemme Kostensenkung)", delegate
            {
                HarmonyMethod clamp = Hm("ValueClampPostfix");
                clamp.priority = Priority.Last; // nach allen anderen Postfixen: der geklemmte Wert ist der, den PoV bekommt
                harmony.Patch(mCatValue, null, clamp);
                costCutClampOn = true;
            });
            Try(failed, "GemText.Rows", delegate { harmony.Patch(mRows, null, Hm("RowsPostfix"), Hm("RowsTranspiler")); });
            Try(failed, "GemItems.ItemOf", delegate { harmony.Patch(mItemOf, null, Hm("ItemOfPostfix")); });
            Try(failed, "GemItems.InstanceOf", delegate { harmony.Patch(mInstanceOf, null, Hm("InstanceOfPostfix")); });
            Try(failed, "XpSources.Award", delegate { harmony.Patch(mAward, null, Hm("AwardPostfix")); });
            // 2.0.0: PoV 7 liest den Rang fast nur noch ueber Node.Rank -> GemLevels.Working (klemmt auf den Hoechstrang)
            if (mLevelsWorking != null) Try(failed, "GemLevels.Working", delegate { harmony.Patch(mLevelsWorking, null, Hm("WorkingPostfix")); });
            else failed.Add("GemLevels.Working fehlt (Gem-Level ueber 5 wirken nur in Auren und Supports)");
            PatchRankReaders(harmony, failed);
            if (auraById.Count > 0 || fireDef != null)
            {
                Try(failed, "GemAuras.Pulse", delegate { harmony.Patch(mPulse, null, Hm("PulsePostfix")); });
                Try(failed, "AuraLooks.Set", delegate { harmony.Patch(mLooksSet, Hm("LookPrefix")); });
                Try(failed, "GemBoard.ReserveOf", delegate { harmony.Patch(mReserveOf, null, Hm("ReservePostfix")); });
                if (mProperties == null) failed.Add("GemText.Properties fehlt (Tooltip zeigt die Reserve weiter in Prozent)");
                else Try(failed, "GemText.Properties", delegate { harmony.Patch(mProperties, null, Hm("PropertiesPostfix")); });
                if (looksOk)
                {
                    int before = failed.Count;
                    Try(failed, "AuraLooks.Tick", delegate { harmony.Patch(mLooksTick, null, Hm("LooksTickPostfix")); });
                    if (failed.Count > before) looksOk = false;
                }
            }
            if (supportByDef.Count > 0)
            {
                Try(failed, "GemBoard.SupportOn", delegate { harmony.Patch(mSupportOn, null, Hm("SupportOnPostfix")); });
                Try(failed, "GemAuras.Buff", delegate { harmony.Patch(mBuff, Hm("BuffPrefix")); });
            }
            if (mArt != null && iconKeys.Count > 0)
                Try(failed, "GemArt.Art", delegate { harmony.Patch(mArt, Hm("ArtPrefix")); });
            string packInfo = InitPack(harmony, failed); // 1.6.0: Uncut Aura Gem, Zonen-Auren, Effekt-Supports
            string nowInfo = InitNow(harmony, failed); // 2.0.10: wirkende Werte im Tooltip
            string volleyInfo = InitVolley(harmony, failed); // 2.0.12: eine Zahlung je Angriff, egal wie viele Projektile
            // 2.4.0: die Stab-Zauber (2.1.0 bis 2.3.6) entfallen, PoV 7.4.0 gibt den Magic_Supremacy-Waffen selbst Gems. Es bleiben
            // der Vertraeglichkeits-Patch (Flaechen in Originalgroesse) und die Umstellung der senf-granted-Gems (MsMigrate).
            string msInfo = InitMsCompat(harmony, failed);
            string cardInfo = InitCard(harmony, failed); // 2.3.6: GE-Zeilen auf PoVs Gem-Karte (ab PoV 7.3.0)
            string holeInfo = InitHoleFx(Config, harmony, failed); // 2.4.1: neues Aussehen von Black Hole (PoVGemLevels.HoleFx.cs)
            string mustInfo = MustCheck(); // 2.4.2: fehlt eines der Pflichtziele (AltAttacks.Add, DealScaled, DealPeriodic; 2.4.4: Shoot)?
            // 2.4.4: was GE aus PoV 7.5.0 liest (eine Zeile fuer Log-Pruefungen)
            string pov75Info = "PoV-Anbindung 2.4.4: GemRuntime.Shoot/" + (mShootFx != null ? mShootFx.GetParameters().Length.ToString() : "-") +
                               " (Geschosse desselben Gems im selben Bild sind bei PoV ab 7.5.0 eine Salve, keine Ausnahme fuer eigene Gems); " +
                               "Aura-Luft-Bit " + povAloftBit + " (" + povAloftFrom + "); Erstkill-Tabellen " +
                               (fTabFirstKill != null ? "erkannt (TableDef.FirstKill), bleiben unberuehrt" : "kennt dieses PoV nicht") + ".";
            povHarmony = harmony;

            int povRows = 0, povFound = 0;
            foreach (ReserveRow r in Reserves)
                if (r.Pov)
                {
                    povRows++;
                    try { if (mCatFind.Invoke(null, new object[] { r.Id }) != null) povFound++; }
                    catch (Exception) { }
                }
            Logger.LogInfo("Auren angelegt: " + auraById.Count + " (" + string.Join(", ", new List<string>(auraById.Keys).ToArray()) + "). " +
                           "Feuer-Aura: " + (fireDef != null ? FireId : "aus") + ". " +
                           "Optik: " + (looksOk ? "eigene Looks (" + Looks.Length + ")" : "PoV-Ringe") + ". " +
                           "Eitr-Reserve: fest (" + reserveById.Count + " Auren, davon PoV " + povFound + "/" + povRows + ")" +
                           (mProperties != null ? "" : ", Tooltip in Prozent") + ". " +
                           "Aura-Supports: " + supportById.Count + " (" + string.Join(", ", new List<string>(supportById.Keys).ToArray()) + "). " +
                           "Icons: " + iconKeys.Count + " Schluessel. Freischaltung: " + UnlockSummary() + ".");
            Logger.LogInfo((gemOk ? "Gems angelegt" : "Gems NICHT vollstaendig angelegt") + " (2.0.0: ohne Kapazitaets-Gem). " +
                           "Rang-Stellen: " + rankSites + " in " + rankMethods + " Methoden, Kostenstellen: " + capSites +
                           ", Tooltip-Stellen: " + rowSites + ". Gem-Level " + (gemOn ? "an (XP-Level bis " + gemMax + ", Bonus ohne Deckel)" : "aus") +
                           ", Level-Deckel durch Kapazitaet " + (capCheckOff ? "AUS (PoV-ResolveNow fehlt)" : "an") + ".");
            Logger.LogInfo("Klemme ueber Level 20: Kostensenkung je Support (PoV 'cheaper', Thrifty Facet) hoechstens 97,5 % = Wert von Level 30, " +
                           (costCutClampOn ? "an" : "AUS (GemCatalog.Value nicht gepatcht)") + "; Kosten-Faktor in GEs Reserve nie negativ.");
            Logger.LogInfo(packInfo);
            Logger.LogInfo(nowInfo);
            Logger.LogInfo(volleyInfo);
            Logger.LogInfo(msInfo);
            Logger.LogInfo(cardInfo);
            Logger.LogInfo(holeInfo);
            Logger.LogInfo(pov75Info);
            if (techCOn) Logger.LogInfo(ThunderBypassInfo()); // 2.4.5
            if (mustMissing.Length > 0) Logger.LogError(mustInfo); else Logger.LogInfo(mustInfo);
            Logger.LogInfo("PoV " + povApiVersion + ": " + registered + " Gems ueber GemCatalog.Register angemeldet" +
                           (registerFailed.Count > 0 ? ", FEHLT: " + string.Join(", ", registerFailed.ToArray()) : "") +
                           ". Schneiden: " + UnlockSummary() + ".");
            if (failed.Count > 0) Logger.LogWarning("Nicht gepatcht: " + string.Join("; ", failed.ToArray()));
            SelfCheck(); // 2.3.5: fehlende Gems laut melden

            // 1.4.2: Config-Sync ueber Jotunn
            string hookError = null;
            if (syncOn)
            {
                try { JotunnSync.Hook(); }
                catch (Exception e) { hookError = e.GetType().Name + ": " + e.Message; }
            }
            if (syncOn && IsDedicatedServer()) StartConfigWatcher();
            if (syncOn && hookError == null)
                Logger.LogInfo("Config-Sync: Jotunn aktiv, " + syncedEntries + " Eintraege kommen im Mehrspieler vom Server (Eitr-Reserve " +
                               (reserveById.Count + upkeepById.Count) + ", Freischaltung, Gem-Level)" +
                               (cfgWatcher != null ? ", Config-Datei wird ueberwacht" : "") + ". Lokale Werte: " + SyncSummary() + ".");
            else
                Logger.LogWarning("Config-Sync AUS (" + (syncError ?? hookError) + "): es gelten die lokalen Werte jedes Spielers.");
        }

        // 1.4.2: Meldung, wenn Jotunn Werte vom Server uebernommen hat (Aufruf aus JotunnSync).
        public static void OnServerConfig(bool initial, ICollection<string> pluginGuids)
        {
            if (pluginGuids != null && !pluginGuids.Contains(PluginGuid)) return;
            log.LogInfo("Config-Sync: Werte vom Server uebernommen (" + (initial ? "beim Verbinden" : "Aenderung") + "): " + SyncSummary() + ".");
        }

        static string SyncSummary()
        {
            float sum = 0f;
            foreach (ConfigEntry<float> e in reserveById.Values) sum += e.Value;
            var up = new List<string>();
            foreach (SupportSpec s in Supports)
            {
                ConfigEntry<float> e;
                if (upkeepById.TryGetValue(s.Id, out e)) up.Add(Num(e.Value));
            }
            return "Eitr-Reserve " + reserveById.Count + " Auren, Summe " + Num(sum) + ", Supports +" + string.Join("/+", up.ToArray()) +
                   "; Freischaltung " + UnlockSummary() + "; Gem-Level " + (cfgGemOn.Value ? "bis " + cfgGemMax.Value : "aus");
        }

        // 1.4.2: Auf dem Dedicated Server die eigene Config-Datei ueberwachen. Aendert sie jemand (z. B. im Hoster-Panel), laedt das
        // Plugin sie im Hauptthread neu; Jotunn haengt an ConfigReloaded und schickt die geaenderten Admin-Werte an alle Spieler.
        static System.IO.FileSystemWatcher cfgWatcher;
        static volatile bool cfgDirty;
        static float cfgReloadAt;

        static bool IsDedicatedServer()
        {
            string p = Paths.ProcessName ?? "";
            return p.IndexOf("server", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void StartConfigWatcher()
        {
            try
            {
                string path = Config.ConfigFilePath;
                var w = new System.IO.FileSystemWatcher(System.IO.Path.GetDirectoryName(path), System.IO.Path.GetFileName(path));
                w.NotifyFilter = System.IO.NotifyFilters.LastWrite | System.IO.NotifyFilters.Size | System.IO.NotifyFilters.FileName;
                w.IncludeSubdirectories = false;
                w.Changed += delegate { cfgDirty = true; };
                w.Created += delegate { cfgDirty = true; };
                w.Renamed += delegate { cfgDirty = true; };
                w.EnableRaisingEvents = true;
                cfgWatcher = w;
            }
            catch (Exception e) { Logger.LogWarning("Config-Datei wird nicht ueberwacht (" + e.Message + "); Aenderungen erst nach einem Neustart."); }
        }

        void Update()
        {
            if (raiseCheck && Time.realtimeSinceStartup >= raiseAt) ProcessRaises(); // 1.5.0: Level-Deckel
            PackTick(); // 1.6.0
            MsCompatTick(); // 2.4.0: nur die einmalige Meldung der Umstellung
            Gems22Tick(); // 2.2.0: Folgetreffer, Black Hole, Freya's Touch, Doom
            Gems23Tick(); // 2.3.0: Brands, Rufe, Draugr's Kiss, Sword-Age, Rime Mantle, Seidr Chant
            if (!cfgDirty) return;
            float now = Time.realtimeSinceStartup;
            if (cfgReloadAt <= 0f) { cfgReloadAt = now + 1f; return; } // kurz warten, bis die Datei fertig geschrieben ist
            if (now < cfgReloadAt) return;
            cfgDirty = false;
            cfgReloadAt = 0f;
            try
            {
                Config.Reload();
                Logger.LogInfo("Config-Datei geaendert und neu geladen: " + SyncSummary() + ". Jotunn schickt geaenderte Werte an die Spieler.");
            }
            catch (Exception e) { Fail("Config neu laden", e); }
        }

        // Alles, was Jotunn-Typen in der Signatur oder im Rumpf hat, liegt hier: Reflection ueber die Plugin-Klasse (Harmony,
        // Offline-Tests) laedt Jotunn so nie mit, und ein Ladefehler bleibt im try/catch des Aufrufers.
        static class JotunnSync
        {
            public static object AdminOnly() { return new ConfigurationManagerAttributes { IsAdminOnly = true }; }

            public static void Hook() { Jotunn.Managers.SynchronizationManager.OnConfigurationSynchronized += OnSynced; }

            static void OnSynced(object sender, Jotunn.Utils.ConfigurationSynchronizationEventArgs e)
            {
                try { OnServerConfig(e.InitialSynchronization, e.UpdatedPluginGUIDs); }
                catch (Exception ex) { Fail("Config-Sync", ex); }
            }
        }

        static HarmonyMethod Hm(string name) { return new HarmonyMethod(typeof(PoVGemLevelsPlugin), name); }

        static void Try(List<string> failed, string what, Action a)
        {
            try { a(); }
            catch (Exception e) { failed.Add(what + " (" + e.GetType().Name + ": " + e.Message + ")"); }
        }

        // 2.0.0: PoV 7 erkennen. Null = passt; sonst, was fehlt (fuer die Abmelde-Meldung). Mod-API ab 1.10 (Gems, aetherische
        // Geschosse) und der Katalog-Eintrag, den die API selbst nutzt (GemCatalog.Register(GemDef, out string)).
        static string Pov7Missing()
        {
            Type tApi = AccessTools.TypeByName("Valheiman.Api.Pov");
            string ver = null;
            if (tApi != null)
            {
                FieldInfo fVer = PovField(tApi, "Version");
                try { ver = fVer != null ? fVer.GetValue(null) as string : null; }
                catch (Exception) { ver = null; }
            }
            povApiVersion = "Mod-API " + (ver ?? "?");
            MethodInfo atLeast = tApi != null ? AccessTools.Method(tApi, "AtLeast", new[] { typeof(int), typeof(int) }) : null;
            bool apiOk = false;
            try { apiOk = atLeast != null && (bool)atLeast.Invoke(null, new object[] { 1, 10 }); }
            catch (Exception) { apiOk = false; }
            Type tDef = AccessTools.TypeByName("PassiveTree.Gems.GemDef");
            Type tc = AccessTools.TypeByName("PassiveTree.Gems.GemCatalog");
            MethodInfo reg = tc != null && tDef != null ? AccessTools.Method(tc, "Register", new[] { tDef, typeof(string).MakeByRefType() }) : null;
            if (apiOk && reg != null && reg.ReturnType == typeof(bool)) return null;
            Type tPlug = AccessTools.TypeByName("PassiveTree.Plugin");
            string pov = null;
            FieldInfo fPovVer = tPlug != null ? PovField(tPlug, "VERSION") : null;
            try { pov = fPovVer != null ? fPovVer.GetValue(null) as string : null; }
            catch (Exception) { pov = null; }
            return "PoV " + (pov ?? "?") + ", " + povApiVersion + (reg == null ? ", ohne GemCatalog.Register" : "");
        }

        // 1.4.2: Jotunn-Config-Sync. Eintraege mit Jotunns ConfigurationManagerAttributes { IsAdminOnly = true } schickt der
        // Server; Jotunn erkennt nur diese Klasse (isinst) und nur in Plugins mit Jotunn-Abhaengigkeit. Tags nie null lassen
        // (Jotunn ruft Tags.FirstOrDefault auf jeden Eintrag auf).
        static bool syncOn = true;
        static int syncedEntries;
        static string syncError;

        static ConfigDescription Synced(string text, AcceptableValueBase range)
        {
            object[] tags = new object[0];
            if (syncOn)
            {
                try { tags = new[] { JotunnAdminOnly() }; syncedEntries++; }
                catch (Exception e) { syncOn = false; syncError = e.GetType().Name + ": " + e.Message; }
            }
            return new ConfigDescription(text + " Im Mehrspieler gilt der Wert des Servers.", range, tags);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static object JotunnAdminOnly() { return JotunnSync.AdminOnly(); }

        public static void BindConfig(ConfigFile cfg)
        {
            const string g = "2 - Gem levels";
            // 2.0.0: PoV 7 schleift nach Charakterlevel (Biom-Leiter 3 ... 125). Die Schalter "Unlock all after Eikthyr",
            // "Unlock after The Elder" und "Boss unlocks" aus 1.6.x gelten nicht mehr (bleiben als verwaiste Zeilen in der Datei).
            cfgCutLevels = cfg.Bind("0 - Unlock", "Cut levels", true, Synced(
                "An: jeder Gem dieses Plugins laesst sich ab dem Charakterlevel seiner Stufe auf PoVs Biom-Leiter schleifen " +
                "(3, 8, 14 Wiesen ... 100, 115, 125 Ebenen; Tabelle in Docs\\Zusatzmods.md). Aus: alle sofort.", null));
            // 2.0.0: Abschnitt "1 - Capacity gem" und "9 - Intern / Config version" (Marker der 1.5.0-Anpassung) sind mit dem
            // Kapazitaets-Gem weggefallen; alte Zeilen bleiben verwaist in der Datei.
            cfgGemOn = cfg.Bind(g, "Enabled", true, Synced(
                "An: Gems mit Hoechstrang 5 (Trigger, Supports, Auren) leveln auf Rang 5 durch Kills weiter und bekommen PoVs " +
                "'+Gem-Level' aus dem Baum, wie PoVs Skill-Gems. Effekte, Zauber und Techniken haben in PoV 7 eigene Raenge bis 15 " +
                "und leveln hier nicht. Aus: Gems wirken wie in Path of Valheiman (gesammelte Erfahrung bleibt gespeichert).", null));
            // 2.0.5 (Entscheidung des Nutzers 04.12.2026): neuer Schluessel mit Standard 15 statt "Max level" = 20, damit bestehende
            // Config-Dateien den neuen Standard bekommen (die alte Zeile bleibt verwaist). Wie PoVs Skill-Gems: Rang/Level bis 15,
            // dazu der Bonus aus Baum und Ausruestung (bis 2.3.6 hoechstens +5, seit 2.4.0 ohne Deckel, siehe WorkingLevel).
            cfgGemMax =cfg.Bind(g, "Max XP level", 15,
                Synced("Hoechstes Gem-Level durch Kill-Erfahrung (Rang 5 = Level 5). Dazu kommt PoVs '+Gem-Level' aus Baum und " +
                       "Ausruestung, seit 2.4.0 ohne Deckel (wie bei PoVs Skill-Gems).", new AcceptableValueRange<int>(5, 100)));
            cfgGemStrength = cfg.Bind(g, "Strength per level", 0.1f,
                Synced("Zusaetzlicher Anteil des Grundwerts je Level ueber 5 (PoV-Raenge: 0,1).", new AcceptableValueRange<float>(0f, 1f)));
            cfgGemCost = cfg.Bind(g, "Capacity cost per level", 0.13333f,
                Synced("Kapazitaetskosten steigen je XP-Level ueber 5 um diesen Anteil (0,13333: Level 15 = 2,3-fach, Level 20 = " +
                       "dreifach). Level aus dem Baum kosten nichts.",
                       new AcceptableValueRange<float>(0f, 2f)));
            cfgGemXp = cfg.Bind(g, "XP factor", 2f,
                Synced("Erfahrung je Level = Faktor x PoV-Charakterkurve. 2: Level 5 bis 20 = etwa 9.600 Kill-Erfahrung " +
                       "(bis 15 entsprechend weniger).",
                       new AcceptableValueRange<float>(0.01f, 100f)));
            cfgMessages = cfg.Bind(g, "Level-up messages", true, "Meldung oben links, wenn ein Gem ein Level steigt. Nur lokal.");
            // 1.4.1: feste Eitr-Reserve je Aura (Schluessel ohne Apostroph, BepInEx verbietet ihn)
            const string r4 = "4 - Eitr reserve";
            EventHandler reserveChanged = delegate { InvalidateBoard(); };
            foreach (ReserveRow r in Reserves)
            {
                ConfigEntry<float> e = cfg.Bind(r4, r.Name.Replace("'", "") + " (" + r.Id + ")", r.Eitr,
                    Synced("Feste Eitr-Reserve " + (r.Pov ? "der PoV-Aura " : "der Aura ") + (r.Id == "senf-block-aura" ? BlockAuraName : r.Name) + " statt Prozent vom " + // 2.0.0: Schluessel bleibt
                           "maximalen Eitr. Supports und Reserve-Effizienz wirken darauf wie bei PoV. Standard " + Num(r.Eitr) + ".",
                           new AcceptableValueRange<float>(0f, 1000f)));
                e.SettingChanged += reserveChanged;
                reserveById[r.Id] = e;
            }
            // 1.4.2: feste Eitr-Aufschlaege der Supports als Config (PoVs Tunables lassen sich in 6.0.16 nicht aendern,
            // Tunables.Adopt ruft niemand auf). ApplyUpkeep schreibt den Wert in PoVs Knob, damit Tooltip und Rechnung ihn lesen.
            EventHandler upkeepChanged = delegate { ApplyUpkeep(); InvalidateBoard(); };
            foreach (SupportSpec s in Supports)
            {
                if (s.Drawback != "upkeep") continue;
                ConfigEntry<float> e = cfg.Bind(r4, s.Name + " upkeep (" + s.Id + ")", s.DrawbackValue,
                    Synced("Fester Eitr-Aufschlag je Verbindung des Supports " + s.Name + " auf Rang 1; wird je Rang um 5 % kleiner " +
                           "(Rang 5 = 80 %). Dazu kommt PoVs eigener Zuschlag je Support-Verbindung (bis PoV 7.2: 5 Eitr, ab PoV 7.3: 20 % der Aura-Reserve). Standard " + Num(s.DrawbackValue) + ".",
                           new AcceptableValueRange<float>(0f, 1000f)));
                e.SettingChanged += upkeepChanged;
                upkeepById[s.Id] = e;
            }
            BindPackConfig(cfg); // 1.6.0: Uncut Aura Gem
            BindEffectConfig(cfg); // 1.6.0 Stufe 2: Quiet Mind, Tempered Facet
            BindBeyondConfig(cfg); // 1.6.0: Uncut Aura Gem beim Beyond-Haendler
            BindGhostConfig(cfg); // 1.6.0 Stufe 5: Werte der Geisterwaffen (synchron)
            BindSpellConfig(cfg); // 2.0.6: Spell-Gems, uebriger Waffenschaden zaehlt als Gem-Art
            BindUncutConfig(cfg); // 2.0.7: ein Uncut Gem fuer alles
            BindGems23Config(cfg); // 2.3.0: Stufen-Schalter und Uncut-Faktor
            BindCutWindowConfig(cfg); // 2.0.7: Schleiffenster mit Suche, Kategorien, Seiten
            BindVolleyConfig(cfg); // 2.0.12: Projektil-Kosten einmal je Angriff
            ApplyConfig();
            EventHandler changed = delegate { ApplyConfig(); InvalidateBoard(); };
            cfgGemOn.SettingChanged += changed;
            cfgGemMax.SettingChanged += changed;
            cfgGemStrength.SettingChanged += changed;
            cfgGemCost.SettingChanged += changed;
            cfgGemXp.SettingChanged += changed;
            // 1.4.2: Freischaltung wirkt sofort (PoV 7 liest GemDef.Level live in GemCut.WhyNot), auch nach einem Sync
            cfgCutLevels.SettingChanged += delegate { ApplyUnlocks(); };
        }

        static void ApplyConfig()
        {
            gemOn = cfgGemOn.Value;
            gemMax = Math.Max(MaxRank, cfgGemMax.Value);
            gemStrength = Math.Max(0f, cfgGemStrength.Value);
            gemCost = Math.Max(0f, cfgGemCost.Value);
            needGem = null;
            levelCache.Clear();
        }

        // ---------------------------------------------------------------- Path of Valheiman aufloesen

        static string ResolvePov()
        {
            tGemDef = AccessTools.TypeByName("PassiveTree.Gems.GemDef");
            tGemInstance = AccessTools.TypeByName("PassiveTree.Gems.GemInstance");
            tNode = AccessTools.TypeByName("PassiveTree.Gems.Node");
            tNodeState = AccessTools.TypeByName("PassiveTree.Gems.NodeState");
            Type tScheme = AccessTools.TypeByName("PassiveTree.Gems.Scheme");
            Type tBoard = AccessTools.TypeByName("PassiveTree.Gems.BoardState");
            tCat = AccessTools.TypeByName("PassiveTree.Gems.GemCatalog");
            Type tPlayer = AccessTools.TypeByName("PassiveTree.Gems.GemPlayer");
            Type tItems = AccessTools.TypeByName("PassiveTree.Gems.GemItems");
            Type tText = AccessTools.TypeByName("PassiveTree.Gems.GemText");
            Type tBoardCalc = AccessTools.TypeByName("PassiveTree.Gems.GemBoard");
            Type tRuntime = AccessTools.TypeByName("PassiveTree.Gems.GemRuntime");
            Type tXp = AccessTools.TypeByName("PassiveTree.XpSources");
            Type tPov = AccessTools.TypeByName("PassiveTree.Plugin");
            tTag = AccessTools.TypeByName("PassiveTree.Gems.Tag");
            if (tGemDef == null || tGemInstance == null || tNode == null || tNodeState == null || tScheme == null || tBoard == null ||
                tCat == null || tPlayer == null || tItems == null || tText == null || tBoardCalc == null || tXp == null || tTag == null)
                return "Gem-Typen";

            fBoardCells = PovField(tBoard, "Cells");
            fSchemeNodes = PovField(tScheme, "Nodes");
            fNodeState = PovField(tNode, "State");
            fNodeWhy = PovField(tNode, "Why");
            fPlayerState = PovField(tPlayer, "state");
            fLastCredited = PovField(tXp, "LastCredited");
            // 2.0.0: GemCatalog.All ist eine Property (Liste), angemeldet wird ueber GemCatalog.Register (Typen festgelegt)
            mCatAllGet = AccessTools.PropertyGetter(tCat, "All");
            mCatRegister = AccessTools.Method(tCat, "Register", new[] { tGemDef, typeof(string).MakeByRefType() });
            mDefTopRank = AccessTools.PropertyGetter(tGemDef, "TopRank");
            fDefLevel = PovField(tGemDef, "Level");
            fDefTint = PovField(tGemDef, "Tint");
            Type tLevels = AccessTools.TypeByName("PassiveTree.Gems.GemLevels");
            mLevelsWorking = tLevels != null ? AccessTools.Method(tLevels, "Working", new[] { tGemInstance, AccessTools.TypeByName("PassiveTree.StatSet") }) : null;
            if (mLevelsWorking != null && mLevelsWorking.ReturnType != typeof(int)) mLevelsWorking = null;
            fCatById = PovField(tCat, "byId");
            fCatByPrefab = PovField(tCat, "byPrefab");
            fCatColours = PovField(tCat, "gemColours");
            fDefNotInDrops = PovField(tGemDef, "NotInDrops");
            fDefFlavor = PovField(tGemDef, "Flavor");
            fDefGrows = PovField(tGemDef, "Grows"); // 2.0.8
            mCatS = AccessTools.Method(tCat, "S");
            mCatFind = AccessTools.Method(tCat, "Find", new[] { typeof(string) });
            mCatOfPrefab = AccessTools.Method(tCat, "OfPrefab", new[] { typeof(string) });
            mCatName = AccessTools.Method(tCat, "Name", new[] { tGemDef });
            mPrefabId = AccessTools.PropertyGetter(tGemDef, "PrefabId");
            mRank = AccessTools.Method(tCat, "Rank", new[] { typeof(float), typeof(int) });
            mKillXp = AccessTools.Method(tXp, "KillXp", new[] { typeof(Character) });
            mAward = AccessTools.Method(tXp, "Award", new[] { typeof(Character), typeof(bool) });
            mXpForLevel = tPov != null ? AccessTools.Method(tPov, "XpForLevel", new[] { typeof(int) }) : null;
            mInvalidate = AccessTools.Method(tPlayer, "Invalidate");
            mSchemeChanged = tRuntime != null ? AccessTools.Method(tRuntime, "SchemeChanged", Type.EmptyTypes) : null;
            // 1.5.0 optional: Level-Deckel durch die Kapazitaet (PoVs eigene Board-Rechnung, ohne Seiteneffekte)
            mResolveNow = AccessTools.Method(tPlayer, "ResolveNow", new[] { tBoard });
            mCapOver = fSchemeNodes != null ? AccessTools.PropertyGetter(fSchemeNodes.DeclaringType, "OverCapacity") : null;
            capCheckOff = mResolveNow == null || mCapOver == null || mCapOver.ReturnType != typeof(bool) ||
                          mResolveNow.ReturnType != fSchemeNodes.DeclaringType;
            mResolve = AccessTools.Method(tBoardCalc, "Resolve");
            mOpens = AccessTools.Method(tItems, "Opens", new[] { typeof(string), tGemDef });
            mItemOf = AccessTools.Method(tItems, "ItemOf", new[] { tGemInstance });
            mInstanceOf = AccessTools.Method(tItems, "InstanceOf", new[] { typeof(ItemDrop.ItemData) });
            mRows = AccessTools.Method(tText, "Rows", new[] { typeof(ItemDrop.ItemData) });
            mRankOfItem = AccessTools.Method(tItems, "RankOf", new[] { typeof(ItemDrop.ItemData) }); // 2.0.0: PoVs Rang (bis 15)
            if (mRankOfItem != null && mRankOfItem.ReturnType != typeof(int)) mRankOfItem = null;

            var fields = new object[] { fBoardCells, fSchemeNodes, fNodeState, fNodeWhy, fPlayerState, fLastCredited, fCatById,
                                        fCatByPrefab, fDefNotInDrops, fDefLevel };
            var names = "Cells,Nodes,State,Why,GemPlayer.state,LastCredited,byId,byPrefab,NotInDrops,GemDef.Level".Split(',');
            for (int i = 0; i < fields.Length; i++) if (fields[i] == null) return names[i];
            var methods = new object[] { mCatS, mCatFind, mCatOfPrefab, mCatName, mPrefabId, mRank, mKillXp, mAward, mInvalidate,
                                         mResolve, mOpens, mItemOf, mInstanceOf, mRows, mCatAllGet, mCatRegister, mDefTopRank };
            names = ("S,Find,OfPrefab,Name,PrefabId,Rank,KillXp,Award,Invalidate,Resolve,Opens,ItemOf,InstanceOf,Rows," +
                     "GemCatalog.All,GemCatalog.Register,GemDef.TopRank").Split(',');
            for (int i = 0; i < methods.Length; i++) if (methods[i] == null) return names[i];
            if (fDefLevel.FieldType != typeof(int) || mDefTopRank.ReturnType != typeof(int)) return "GemDef.Level/TopRank";
            if (fLastCredited.FieldType != typeof(ZDOID) || mRows.ReturnType != typeof(List<string>))
                return "Signaturen";
            mSupportsFn = AccessTools.Method(tBoardCalc, "Supports", new[] { tGemDef, tGemDef });
            if (mSupportsFn != null && mSupportsFn.ReturnType != typeof(bool)) mSupportsFn = null; // optional: Support-Regeln
            // 1.4.1 optional: Tooltip-Zeile "Eitr reserve" mit festem Wert
            mDefOf = AccessTools.Method(tItems, "DefOf", new[] { typeof(ItemDrop.ItemData) });
            mProperties = AccessTools.Method(tText, "Properties", new[] { typeof(ItemDrop.ItemData) });
            Type tLoc = AccessTools.TypeByName("PassiveTree.L");
            mLocId = tLoc != null ? AccessTools.Method(tLoc, "Id", new[] { typeof(string), typeof(string) }) : null;
            if (mDefOf == null || mProperties == null || mLocId == null || mLocId.ReturnType != typeof(string) ||
                mProperties.ReturnType != typeof(IEnumerable<KeyValuePair<string, string>>))
                mProperties = null;

            FieldInfo fRank = PovField(tGemInstance, "Rank"), fIid = PovField(tGemInstance, "Iid"),
                      fDef = PovField(tGemInstance, "Def"), fGem = PovField(tNode, "Gem"), fCap = PovField(tNode, "Capacity");
            if (fRank == null || fRank.FieldType != typeof(int) || fIid == null || fIid.FieldType != typeof(string) || fDef == null ||
                fDef.FieldType != tGemDef || fGem == null || fGem.FieldType != tGemInstance || fCap == null || fCap.FieldType != typeof(float))
                return "GemInstance/Node-Felder";
            giRank = Getter<int>(fRank);
            giIid = Getter<string>(fIid);
            giDef = Getter<object>(fDef);
            nodeGem = Getter<object>(fGem);
            setNodeCapacity = Setter<float>(fCap);
            FieldInfo fId = PovField(tGemDef, "Id");
            if (fId == null || fId.FieldType != typeof(string)) return "GemDef.Id";
            defId = Getter<string>(fId);
            Type tArt = AccessTools.TypeByName("PassiveTree.Gems.GemArt");
            mArt = tArt != null ? AccessTools.Method(tArt, "Art", new[] { typeof(string) }) : null; // optional: nur Icons
            if (mArt != null && mArt.ReturnType != typeof(Sprite)) mArt = null;
            return null;
        }

        static string ResolveAuraMembers()
        {
            Type tCat = PoVGemLevelsPlugin.tCat;
            Type tTun = AccessTools.TypeByName("PassiveTree.Tunables");
            Type tKnob = tTun != null ? tTun.GetNestedType("Knob", BindingFlags.Public | BindingFlags.NonPublic) : null;
            tStat = AccessTools.TypeByName("PassiveTree.Stat");
            tMod = AccessTools.TypeByName("PassiveTree.Mod");
            Type tAuras = AccessTools.TypeByName("PassiveTree.Gems.GemAuras");
            Type tLooks = AccessTools.TypeByName("PassiveTree.AuraLooks");
            if (tTun == null || tKnob == null || tStat == null || tMod == null || tAuras == null || tLooks == null) return "Typen";
            mCatA = AccessTools.Method(tCat, "A");
            mDefNum = AccessTools.Method(tGemDef, "Num", new[] { typeof(string), typeof(float), typeof(bool) });
            mDefP = AccessTools.Method(tGemDef, "P", new[] { typeof(string) });
            mTunOf = AccessTools.Method(tTun, "Of", new[] { typeof(string) });
            fTunById = PovField(tTun, "byId");
            fKnobBase = PovField(tKnob, "Base"); // optional (1.4.2): Support-Aufschlaege aus der Config
            if (fKnobBase != null && fKnobBase.FieldType != typeof(float)) fKnobBase = null;
            cKnob = AccessTools.Constructor(tKnob, new[] { typeof(string), tStat, typeof(string), typeof(float), typeof(bool), typeof(string) });
            cMod = AccessTools.Constructor(tMod, new[] { tStat, typeof(float), typeof(bool) });
            mSchemeGet = AccessTools.PropertyGetter(fPlayerState.DeclaringType, "Scheme");
            mOverCap = AccessTools.PropertyGetter(fSchemeNodes.DeclaringType, "OverCapacity");
            mWorking = AccessTools.Method(tAuras, "Working", Type.EmptyTypes);
            mAuraRadius = AccessTools.Method(tAuras, "Radius", new[] { tNode });
            mAuraStrength = AccessTools.Method(tAuras, "Strength", new[] { tNode });
            mBuff = AccessTools.Method(tAuras, "Buff");
            mPulse = AccessTools.Method(tAuras, "Pulse", new[] { typeof(Player) });
            mLooksSet = AccessTools.Method(tLooks, "Set", new[] { typeof(string), typeof(float) });
            mReserveOf = AccessTools.Method(mResolve.DeclaringType, "ReserveOf", new[] { tNode, typeof(float), typeof(float) });
            // 2.3.6 optional (ab PoV 7.3.0): jeder Support erhoeht die Reserve um einen Anteil (gem.board.support-reserve-inc) statt um
            // feste 5 Eitr. Fehlt die Methode (PoV 7.2.1), gilt die bisherige Regel.
            mReserveInc = mResolve.DeclaringType.GetMethod("SupportReserveInc", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                                                           new[] { tNode }, null);
            if (mReserveInc != null && mReserveInc.ReturnType != typeof(float)) mReserveInc = null;
            fDefBossKey = PovField(tGemDef, "BossKey");
            fDefBossName = PovField(tGemDef, "BossName");
            fDefParams = PovField(tGemDef, "Params");
            fDefPct = PovField(tGemDef, "PctParam");
            fDefName = PovField(tGemDef, "Name");
            fNodeMods = PovField(tNode, "Mods");
            fCostMore = fNodeMods != null ? PovField(fNodeMods.FieldType, "CostMore") : null;
            // Optional (1.4.0): Mod.Over_(Stat, Wert, Subject[]) fuer Auren nur auf eine Schadensart oder auf Slams
            tSubject = AccessTools.TypeByName("PassiveTree.Subject");
            if (tSubject != null) mModOver = AccessTools.Method(tMod, "Over_", new[] { tStat, typeof(float), tSubject.MakeArrayType() });
            var all = new object[] { mCatA, mDefNum, mDefP, mTunOf, fTunById, cKnob, cMod, mSchemeGet, mOverCap, mWorking, mAuraRadius,
                                     mAuraStrength, mBuff, mPulse, mLooksSet, mReserveOf, fDefBossKey, fDefBossName, fDefParams, fDefPct,
                                     fDefName, fNodeMods, fCostMore };
            string[] names = ("A,Num,P,Tunables.Of,Tunables.byId,Knob(),Mod(),GemPlayer.Scheme,OverCapacity,Working,Radius,Strength,Buff," +
                              "Pulse,AuraLooks.Set,ReserveOf,BossKey,BossName,Params,PctParam,Name,Node.Mods,CostMore").Split(',');
            for (int i = 0; i < all.Length; i++) if (all[i] == null) return names[i];
            if (mBuff.GetParameters().Length != 5 || mReserveOf.ReturnType != typeof(float) || fCostMore.FieldType != typeof(float)) return "Signaturen";
            return null;
        }

        // Teil 4: nur sinnvoll, wenn die Aura-Teile (Knobs, Buff, Node.Mods) schon aufgeloest sind.
        static string ResolveSupportMembers()
        {
            Type tCat = PoVGemLevelsPlugin.tCat;
            Type tBoardCalc = mResolve.DeclaringType;
            mCatValue = AccessTools.Method(tCat, "Value", new[] { tGemDef, typeof(string), typeof(int) });
            mDefDrawback = AccessTools.Method(tGemDef, "Drawback", new[] { typeof(string), typeof(float), typeof(bool) });
            mSupportOn = AccessTools.Method(tBoardCalc, "SupportOn", new[] { tGemInstance, tGemDef });
            Type tMods = fNodeMods.FieldType;
            fEffectInc = PovField(tMods, "EffectInc");
            fAreaInc = PovField(tMods, "AreaInc");
            fNodeSupports = PovField(tNode, "Supports");
            var all = new object[] { mCatValue, mDefDrawback, mSupportsFn, mSupportOn, fEffectInc, fAreaInc, fNodeSupports };
            string[] names = "Value,Drawback,Supports,SupportOn,EffectInc,AreaInc,Node.Supports".Split(',');
            for (int i = 0; i < all.Length; i++) if (all[i] == null) return names[i];
            if (mSupportsFn == null) return "Supports";
            if (mCatValue.ReturnType != typeof(float) || mSupportOn.ReturnType != tMods ||
                fEffectInc.FieldType != typeof(float) || fAreaInc.FieldType != typeof(float) || !typeof(IList).IsAssignableFrom(fNodeSupports.FieldType))
                return "Signaturen";
            try { moveStat = Enum.Parse(tStat, "MoveSpeedPct"); }
            catch (Exception) { return "Stat MoveSpeedPct"; }
            return null;
        }

        // Teil 5: Schaden, Krit und Werte fuer die Feuer-Aura (mit Mono.Cecil in PoV 6.0.16 geprueft, siehe Docs\Zusatzmods.md).
        static string ResolveFireMembers()
        {
            Type tCast = AccessTools.TypeByName("PassiveTree.Gems.GemCast");
            Type tRuntime = AccessTools.TypeByName("PassiveTree.Gems.GemRuntime");
            Type tHits = AccessTools.TypeByName("PassiveTree.Gems.GemHits");
            Type tStatSet = AccessTools.TypeByName("PassiveTree.StatSet");
            Type tAuras = AccessTools.TypeByName("PassiveTree.Gems.GemAuras");
            if (tCast == null || tRuntime == null || tHits == null || tStatSet == null || tAuras == null) return "Typen";
            mCastOwn = AccessTools.Method(tCast, "Own", new[] { tNode });
            mCastProfile = AccessTools.Method(tCast, "Profile", new[] { tGemDef });
            mCastScope = AccessTools.Method(tCast, "Scope", new[] { tGemDef });
            mPeriodic = AccessTools.Method(tCast, "Periodic", new[] { typeof(HitData.DamageTypes).MakeByRefType(), tNode });
            mEnemiesNear = AccessTools.Method(tRuntime, "EnemiesNear", new[] { typeof(Vector3), typeof(float), typeof(Player) });
            mDealPeriodic = DealPeriodicOf(tHits);
            mDealPeriodicPatch = MustFind("GemHits.DealPeriodic", delegate { return DealPeriodicInnerOf(tHits); }) ?? mDealPeriodic; // 2.4.0: Patch-Ziel = innerste Form; 2.4.2 (H9): ohne Abbruch
            mStatGet = AccessTools.Method(tStatSet, "Get", new[] { tStat });
            mBearerOnly = AccessTools.Method(tAuras, "BearerOnly", new[] { tNode });
            var all = new object[] { mCastOwn, mPeriodic, mEnemiesNear, mDealPeriodic, mStatGet };
            string[] names = "GemCast.Own,GemCast.Periodic,GemRuntime.EnemiesNear,GemHits.DealPeriodic,StatSet.Get".Split(',');
            for (int i = 0; i < all.Length; i++) if (all[i] == null) return names[i];
            try { intStat = StatOf("AttrIntelligence"); } // im Spiel "Intelligence" (bis PoV 7.1.0 AttrSpirit, 2.2.0: beide)
            catch (Exception) { return "Stat AttrIntelligence/AttrSpirit"; }
            // Krit wie bei PoVs Gem-Treffern: Chance ueber CriticalHits.Weapon, Multiplikator 1,5 + Bonus (CriticalHits.Scale)
            Type tCrit = AccessTools.TypeByName("PassiveTree.CriticalHits");
            Type tProfile = mCastProfile != null ? mCastProfile.ReturnType : null;
            Type tSubjects = mCastScope != null ? mCastScope.ReturnType : null;
            if (tCrit != null && tProfile != null && tSubjects != null)
            {
                mCritWeapon = AccessTools.Method(tCrit, "Weapon", new[] { tProfile, tStatSet, tSubjects });
                mCritBonus = AccessTools.Method(tCrit, "Bonus", new[] { tProfile, tStatSet, tSubjects, typeof(bool), tSubjects });
                mCritScale = AccessTools.Method(tCrit, "Scale", new[] { typeof(float), typeof(float) });
            }
            if (mCritWeapon == null || mCritBonus == null || mCritScale == null)
                log.LogWarning(FireName + ": PoV-Krit nicht gefunden, die Aura trifft ohne Krit.");
            Type tNet = AccessTools.TypeByName("PassiveTree.DamageNet");
            if (tNet != null) mMarkCrit = AccessTools.Method(tNet, "MarkCrit", new[] { typeof(Character) });
            Type tShield = AccessTools.TypeByName("Valheiman.Api.Shield");
            if (tShield != null)
            {
                mShieldMax = AccessTools.PropertyGetter(tShield, "Max");
                mShieldOn = AccessTools.PropertyGetter(tShield, "Enabled");
            }
            if (mShieldMax == null) log.LogWarning(FireName + ": Energy Shield (Valheiman.Api.Shield.Max) nicht gefunden, Schaden nur nach Leben.");
            return null;
        }

        // Eigene Aura-Optik: PoVs AuraLooks-Bausteine (Look, Layer, Rig, MakeLine, MakeParticles, Update) per Reflection.
        static string ResolveLookMembers()
        {
            Type tLooks = AccessTools.TypeByName("PassiveTree.AuraLooks");
            if (tLooks == null) return "AuraLooks";
            const BindingFlags nf = BindingFlags.Public | BindingFlags.NonPublic;
            tLook = tLooks.GetNestedType("Look", nf);
            tLayer = tLooks.GetNestedType("Layer", nf);
            tRig = tLooks.GetNestedType("Rig", nf);
            if (tLook == null || tLayer == null || tRig == null) return "Look/Layer/Rig";
            fLooksArr = PovField(tLooks, "looks");
            fPovMaskKey = PovField(tLooks, "MaskKey");
            povAloftBit = AloftBitOf(tLooks, out povAloftFrom); // 2.4.4: 512 bis PoV 7.4.0, 1024 ab 7.5.0 (neue Aura Hird's Bulwark)
            mMakeLine = AccessTools.Method(tLooks, "MakeLine", new[] { typeof(Transform), typeof(bool), typeof(bool) });
            mMakeParticles = AccessTools.Method(tLooks, "MakeParticles", new[] { typeof(Transform), tLayer });
            mHideRim = AccessTools.Method(tLooks, "HideRim", new[] { tRig });
            mOffLine = AccessTools.Method(tLooks, "Off");
            mLooksTick = AccessTools.Method(tLooks, "Tick", Type.EmptyTypes);
            MethodInfo mUpd = AccessTools.Method(tLooks, "Update", new[] { tRig, typeof(Player), typeof(bool), typeof(float), typeof(bool),
                                                                           typeof(Vector3), typeof(bool), typeof(float), typeof(float) });
            // 2.2.0: ab PoV 7.1.1 mit "bool plain" (Aura-Effekt-Schalter im Aussehen-Fenster); fuer eigene Auren false = volle Optik wie bisher
            if (mUpd == null) mUpd = AccessTools.Method(tLooks, "Update", new[] { tRig, typeof(Player), typeof(bool), typeof(float), typeof(bool),
                                                                        typeof(Vector3), typeof(bool), typeof(float), typeof(float), typeof(bool) });
            MethodInfo mGround = AccessTools.Method(tLooks, "GroundUnder", new[] { typeof(Vector3), typeof(bool).MakeByRefType() });
            MethodInfo mMax = AccessTools.Method(tLooks, "MaxLife", new[] { tRig });
            fRigLook = PovField(tRig, "Look"); fRigRoot = PovField(tRig, "Root"); fRigId = PovField(tRig, "Id");
            fRigRim = PovField(tRig, "Rim"); fRigSoft = PovField(tRig, "Soft"); fRigCore = PovField(tRig, "Core");
            fRigWave = PovField(tRig, "Wave"); fRigArcs = PovField(tRig, "Arcs"); fRigCrown = PovField(tRig, "Crown");
            fRigJitter = PovField(tRig, "CrownJitter"); fRigPs = PovField(tRig, "Ps"); fRigOwed = PovField(tRig, "Owed");
            fRigLamp = PovField(tRig, "Lamp");
            FieldInfo fAlpha = PovField(tRig, "Alpha"), fGroundY = PovField(tRig, "GroundY"), fRadius = PovField(tRig, "Radius"),
                      fOffAt = PovField(tRig, "OffAt"), fAloftAlpha = PovField(tRig, "AloftAlpha"), fOn = PovField(tRig, "On"),
                      fLive = PovField(tRig, "Live"), fHeights = PovField(tRig, "HeightsReady"), fRoll = PovField(tRig, "Roll"),
                      fOwner = PovField(tRig, "Owner");
            var all = new object[] { fLooksArr, fPovMaskKey, mMakeLine, mMakeParticles, mHideRim, mOffLine, mLooksTick, mUpd, mGround, mMax,
                                     fRigLook, fRigRoot, fRigId, fRigRim, fRigSoft, fRigCore, fRigWave, fRigArcs, fRigCrown, fRigJitter, fRigPs,
                                     fRigOwed, fRigLamp, fAlpha, fGroundY, fRadius, fOffAt, fAloftAlpha, fOn, fLive, fHeights, fRoll, fOwner };
            string[] names = ("looks,MaskKey,MakeLine,MakeParticles,HideRim,Off,Tick,Update,GroundUnder,MaxLife,Rig.Look,Rig.Root,Rig.Id,Rig.Rim," +
                              "Rig.Soft,Rig.Core,Rig.Wave,Rig.Arcs,Rig.Crown,Rig.CrownJitter,Rig.Ps,Rig.Owed,Rig.Lamp,Rig.Alpha,Rig.GroundY," +
                              "Rig.Radius,Rig.OffAt,Rig.AloftAlpha,Rig.On,Rig.Live,Rig.HeightsReady,Rig.Roll,Rig.Owner").Split(',');
            for (int i = 0; i < all.Length; i++) if (all[i] == null) return names[i];
            if (!fRigPs.FieldType.IsArray || fRigLamp.FieldType != typeof(Light) || fOwner.FieldType != typeof(Player) || fRoll.FieldType != typeof(int))
                return "Rig-Feldtypen";
            mPsClear = fRigPs.FieldType.GetElementType().GetMethod("Clear", new[] { typeof(bool) });
            if (mPsClear == null) return "ParticleSystem.Clear";
            try
            {
                rigUpdate = (RigUpdateFn)Call(mUpd, typeof(RigUpdateFn), null, new[] { typeof(object), typeof(Player), typeof(bool), typeof(float),
                                              typeof(bool), typeof(Vector3), typeof(bool), typeof(float), typeof(float) });
                groundUnder = (GroundFn)Call(mGround, typeof(GroundFn), typeof(float), new[] { typeof(Vector3), typeof(bool).MakeByRefType() });
                rigMaxLife = (Func<object, float>)Call(mMax, typeof(Func<object, float>), typeof(float), new[] { typeof(object) });
                rigOffAt = Getter<float>(fOffAt);
                rigSetAlpha = Setter<float>(fAlpha); rigSetGroundY = Setter<float>(fGroundY); rigSetRadius = Setter<float>(fRadius);
                rigSetOffAt = Setter<float>(fOffAt); rigSetAloftAlpha = Setter<float>(fAloftAlpha);
                rigSetOn = Setter<bool>(fOn); rigSetLive = Setter<bool>(fLive); rigSetHeights = Setter<bool>(fHeights);
                rigSetRoll = Setter<int>(fRoll); rigSetOwner = Setter<Player>(fOwner);
                FieldInfo fNview = PovField(typeof(Character), "m_nview");
                if (fNview == null) return "Character.m_nview";
                charZdo = ZdoGetter(fNview);
            }
            catch (Exception e) { return "Delegaten (" + e.GetType().Name + ": " + e.Message + ")"; }
            return null;
        }

        // ((Character)o).m_nview: null oder ungueltig -> null, sonst GetZDO().
        static Func<object, ZDO> ZdoGetter(FieldInfo fNview)
        {
            Type tNv = fNview.FieldType;
            MethodInfo isValid = tNv.GetMethod("IsValid", Type.EmptyTypes), getZdo = tNv.GetMethod("GetZDO", Type.EmptyTypes);
            if (isValid == null || getZdo == null || getZdo.ReturnType != typeof(ZDO)) throw new MissingMethodException("ZNetView.IsValid/GetZDO");
            var dm = new DynamicMethod("senf_zdo", typeof(ZDO), new[] { typeof(object) }, typeof(PoVGemLevelsPlugin), true);
            ILGenerator il = dm.GetILGenerator();
            Label none = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Castclass, typeof(Character));
            EmitLoad(il, fNview);
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Brfalse_S, none);
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Callvirt, isValid);
            il.Emit(OpCodes.Brfalse_S, none);
            il.Emit(OpCodes.Callvirt, getZdo);
            il.Emit(OpCodes.Ret);
            il.MarkLabel(none);
            il.Emit(OpCodes.Pop);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
            return (Func<object, ZDO>)dm.CreateDelegate(typeof(Func<object, ZDO>));
        }

        // Delegat auf eine (auch private) statische Methode; ein erster object-Parameter wird auf ihren Typ gecastet.
        // 2.2.0: Argumente fuer MethodInfo.Invoke um neue Parameter am Ende ergaenzen (Standardwert der Signatur, sonst null/default).
        // 2.2.1 (PoV 7.2.0+: GemHits.DealPeriodic hat einen 5. Parameter "Node e = null"; die 4er-Fassung gibt es nicht mehr):
        // erst die alte Fassung (bis 7.1.x), sonst die neue. Aufrufe gehen ueber PadArgs, der Knoten bleibt null wie bei PoVs eigener
        // Schnittstelle fuer fremde Auren (Valheiman.Api.AuraPulse.DamageOverTime): kein GemHits.Applying, also kein DotApplied-
        // Ereignis und keine Ernte fuer Living Pyre, genau wie unter 7.0.2/7.1.2.
        internal static MethodInfo DealPeriodicOf(Type tHits)
        {
            if (tHits == null) return null;
            MethodInfo m = AccessTools.Method(tHits, "DealPeriodic", new[] { typeof(Character), typeof(Player), typeof(HitData.DamageTypes), typeof(HitData.HitType) });
            if (m != null) return m;
            foreach (MethodInfo c in AccessTools.GetDeclaredMethods(tHits))
            {
                if (c.Name != "DealPeriodic") continue;
                ParameterInfo[] ps = c.GetParameters();
                if (ps.Length < 5 || ps[0].ParameterType != typeof(Character) || ps[1].ParameterType != typeof(Player) ||
                    ps[2].ParameterType != typeof(HitData.DamageTypes) || ps[3].ParameterType != typeof(HitData.HitType)) continue;
                bool tailOptional = true;
                for (int i = 4; i < ps.Length; i++) if (!ps[i].IsOptional && ps[i].ParameterType.IsValueType) tailOptional = false;
                if (tailOptional) return c;
            }
            return null;
        }

        // 2.4.0 (PoV 7.4.0): GemHits.DealPeriodic(c, from, d, kind, e) ist nur noch Huelle um die Form mit sieben Parametern
        // (..., prepared, canIgnite); GemAuras.Retort, GemHits.DealPatch und PoVs Api rufen die innere Form direkt. AUFRUFE gehen
        // weiter ueber DealPeriodicOf (fuenf Parameter, PadArgs), PATCHES haengen an der innersten Form: die Form mit den meisten
        // Parametern, deren erste vier passen. Unter PoV bis 7.3.0 ist das dieselbe Methode wie DealPeriodicOf.
        internal static MethodInfo DealPeriodicInnerOf(Type tHits)
        {
            if (tHits == null) return null;
            MethodInfo best = null;
            foreach (MethodInfo c in AccessTools.GetDeclaredMethods(tHits))
            {
                if (c.Name != "DealPeriodic") continue;
                ParameterInfo[] ps = c.GetParameters();
                if (ps.Length < 4 || ps[0].ParameterType != typeof(Character) || ps[1].ParameterType != typeof(Player) ||
                    ps[2].ParameterType != typeof(HitData.DamageTypes) || ps[3].ParameterType != typeof(HitData.HitType)) continue;
                if (best == null || ps.Length > best.GetParameters().Length) best = c;
            }
            return best;
        }

        // 2.4.0 (PoV 7.4.0): GemHits.Deal ist nur noch Huelle um DealScaled(c, from, d, origin, e, push, area, share, extraTags,
        // additionalProjectile); SpellGems.VortexTick, NewSpells.Loose, DropSpells.SparksRun und RavenPool.Return rufen DealScaled
        // direkt. Patch-Ziel ist DealScaled, wenn es die Parameter des Prefix traegt (c, d, origin, e, area), sonst Deal.
        // NIE beide patchen: Deal ruft DealScaled, die Effekt-Supports wirkten sonst doppelt.
        internal static MethodInfo DealInnerOf(Type tHits)
        {
            if (tHits == null) return null;
            foreach (MethodInfo c in AccessTools.GetDeclaredMethods(tHits))
            {
                if (c.Name != "DealScaled") continue;
                ParameterInfo[] ps = c.GetParameters();
                if (ps.Length < 7 || ps[0].ParameterType != typeof(Character) || ps[1].ParameterType != typeof(Player) ||
                    ps[2].ParameterType != typeof(HitData.DamageTypes) || ps[3].ParameterType != typeof(Vector3)) continue;
                if (HasParams(c, "c", "d", "origin", "e", "area")) return c;
            }
            return AccessTools.Method(tHits, "Deal");
        }

        internal static bool HasParams(MethodInfo m, params string[] names)
        {
            if (m == null) return false;
            ParameterInfo[] ps = m.GetParameters();
            foreach (string n in names)
            {
                bool found = false;
                foreach (ParameterInfo p in ps) if (p.Name == n) { found = true; break; }
                if (!found) return false;
            }
            return true;
        }

        // 2.4.0 (PoV 7.4.0): AltAttacks.Add(Provider p, bool refresh = true); bis 7.3.0 Add(Provider p). Aufruf ueber PadArgs.
        internal static MethodInfo AltAddOf(Type tAlt, Type tProv)
        {
            if (tAlt == null || tProv == null) return null;
            MethodInfo best = null;
            foreach (MethodInfo c in AccessTools.GetDeclaredMethods(tAlt))
            {
                if (c.Name != "Add" || !c.IsStatic) continue;
                ParameterInfo[] ps = c.GetParameters();
                if (ps.Length < 1 || ps[0].ParameterType != tProv) continue;
                bool tailOptional = true;
                for (int i = 1; i < ps.Length; i++) if (!ps[i].IsOptional) tailOptional = false;
                if (!tailOptional) continue;
                if (best == null || ps.Length < best.GetParameters().Length) best = c;
            }
            return best;
        }

        static object[] PadArgs(MethodInfo m, object[] a)
        {
            ParameterInfo[] ps = m.GetParameters();
            if (a.Length >= ps.Length) return a;
            var r = new object[ps.Length];
            Array.Copy(a, r, a.Length);
            for (int i = a.Length; i < ps.Length; i++)
                r[i] = ps[i].IsOptional && ps[i].DefaultValue != DBNull.Value ? ps[i].DefaultValue : ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
            return r;
        }

        // 2.2.0 (PoV 7.1.1+: Attribute heissen AttrStrength/AttrDexterity/AttrIntelligence statt AttrMight/AttrFinesse/AttrSpirit, gleiche
        // Zahlen 246-248): Stat-Namen in beide Richtungen, der verlangte Name zuerst. So laeuft dieselbe DLL unter 7.0.2 und 7.1.2.
        internal static readonly string[][] StatAliases =
        {
            new[] { "AttrStrength", "AttrMight" }, new[] { "AttrDexterity", "AttrFinesse" }, new[] { "AttrIntelligence", "AttrSpirit" }
        };

        internal static string[] StatNames(string name)
        {
            foreach (string[] pair in StatAliases)
            {
                if (pair[0] == name) return new[] { pair[0], pair[1] };
                if (pair[1] == name) return new[] { pair[1], pair[0] };
            }
            return new[] { name };
        }

        // Wie Enum.Parse(tStat, name), aber mit dem Namen der anderen PoV-Fassung als Rueckfall; wirft wie Enum.Parse, wenn keiner passt.
        static object StatOf(string name)
        {
            foreach (string n in StatNames(name)) if (Enum.IsDefined(tStat, n)) return Enum.Parse(tStat, n);
            return Enum.Parse(tStat, name);
        }

        static Delegate Call(MethodInfo m, Type delegateType, Type ret, Type[] args)
        {
            var dm = new DynamicMethod("call_" + m.Name, ret, args, typeof(PoVGemLevelsPlugin), true);
            ILGenerator il = dm.GetILGenerator();
            ParameterInfo[] ps = m.GetParameters();
            for (int i = 0; i < args.Length; i++)
            {
                il.Emit(OpCodes.Ldarg, (short)i);
                if (args[i] == typeof(object) && ps[i].ParameterType != typeof(object)) il.Emit(OpCodes.Castclass, ps[i].ParameterType);
            }
            // 2.2.0: neue Parameter am Ende (z. B. AuraLooks.Update "bool plain" ab PoV 7.1.1) bekommen false/0/null
            for (int i = args.Length; i < ps.Length; i++)
            {
                Type t = ps[i].ParameterType;
                if (t == typeof(float)) il.Emit(OpCodes.Ldc_R4, 0f);
                else if (t == typeof(bool) || t == typeof(int) || t.IsEnum) il.Emit(OpCodes.Ldc_I4_0);
                else if (!t.IsValueType) il.Emit(OpCodes.Ldnull);
                else throw new ArgumentException("Parameter " + ps[i].Name + " (" + t.Name + ") ohne Standardwert");
            }
            il.Emit(OpCodes.Call, m);
            il.Emit(OpCodes.Ret);
            return dm.CreateDelegate(delegateType);
        }

        // Schnelle Feldzugriffe ohne Reflection pro Aufruf (C# 5 kennt keine ref-Rueckgaben fuer AccessTools.FieldRef).
        static Func<object, T> Getter<T>(FieldInfo f)
        {
            var dm = new DynamicMethod("get_" + f.Name, typeof(T), new[] { typeof(object) }, typeof(PoVGemLevelsPlugin), true);
            ILGenerator il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Castclass, f.DeclaringType);
            EmitLoad(il, f);
            il.Emit(OpCodes.Ret);
            return (Func<object, T>)dm.CreateDelegate(typeof(Func<object, T>));
        }

        static Action<object, T> Setter<T>(FieldInfo f)
        {
            var dm = new DynamicMethod("set_" + f.Name, null, new[] { typeof(object), typeof(T) }, typeof(PoVGemLevelsPlugin), true);
            ILGenerator il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Castclass, f.DeclaringType);
            il.Emit(OpCodes.Ldarg_1);
            EmitStore(il, f);
            il.Emit(OpCodes.Ret);
            return (Action<object, T>)dm.CreateDelegate(typeof(Action<object, T>));
        }

        // ---------------------------------------------------------------- Teil 1: Gem anlegen

        // Legt den Kapazitaets-Gem und (wenn moeglich) Auren und Aura-Supports im PoV-Katalog an. Rueckgabe: Kapazitaets-Gem in Ordnung.
        static bool InjectGems(bool withAuras, bool withSupports, bool withFire)
        {
            object fire = null;
            bool ok = false;
            var auraDefs = new List<KeyValuePair<AuraSpec, object>>();
            var supportDefs = new List<KeyValuePair<SupportSpec, object>>();
            try
            {
                var fresh = new List<object>();
                if (withAuras)
                    foreach (AuraSpec a in Auras)
                    {
                        try
                        {
                            object d = mCatFind.Invoke(null, new object[] { a.Id });
                            if (d == null) { d = MakeAuraDef(a); fresh.Add(d); }
                            auraDefs.Add(new KeyValuePair<AuraSpec, object>(a, d));
                        }
                        catch (Exception e) { Fail("Aura " + a.Id, e); }
                    }
                if (withAuras && withFire)
                {
                    try
                    {
                        fire = mCatFind.Invoke(null, new object[] { FireId });
                        if (fire == null) { fire = MakeFireDef(); fresh.Add(fire); }
                    }
                    catch (Exception e) { Fail("Aura " + FireId, e); fire = null; }
                }
                if (withAuras && withSupports)
                    foreach (SupportSpec s in Supports)
                    {
                        try
                        {
                            object d = mCatFind.Invoke(null, new object[] { s.Id });
                            if (d == null) { d = MakeSupportDef(s); fresh.Add(d); }
                            supportDefs.Add(new KeyValuePair<SupportSpec, object>(s, d));
                        }
                        catch (Exception e) { Fail("Support " + s.Id, e); }
                    }
                if (withAuras) MakePackDefs(fresh); // 1.6.0 Stufe 2: Effekte und Flueche

                // 2.0.0: jeden neuen Gem ueber PoVs GemCatalog.Register anmelden (der Weg der Mod-API; Liste, Knobs, Items, Waffen).
                foreach (object d in fresh) CatalogAdd(d);
                // Nachschlage-Tabellen sofort neu bauen (Register leert sie)
                mCatFind.Invoke(null, new object[] { "" });
                mCatOfPrefab.Invoke(null, new object[] { "" });
                if (withAuras) System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(fTunById.DeclaringType.TypeHandle);

                foreach (KeyValuePair<SupportSpec, object> kv in supportDefs)
                {
                    RegisterKnobs(kv.Value);
                    if (!Register(kv.Value, new Color(0.25f, 0.72f, 0.55f))) { log.LogWarning("Support " + kv.Key.Id + " nicht sauber im PoV-Katalog."); continue; }
                    supportById[kv.Key.Id] = kv.Key;
                    supportByDef[kv.Value] = kv.Key;
                }
                if (withAuras) RegisterPackDefs(); // 1.6.0 Stufe 2

                foreach (KeyValuePair<AuraSpec, object> kv in auraDefs)
                {
                    AuraSpec a = kv.Key;
                    RegisterKnobs(kv.Value);
                    if (!Register(kv.Value, new Color(0.62f, 0.42f, 0.92f))) { log.LogWarning("Aura " + a.Id + " nicht sauber im PoV-Katalog."); continue; }
                    ResolveAuraMods(a);
                    auraById[a.Id] = a;
                }

                if (fire != null)
                {
                    RegisterKnobs(fire);
                    if (Register(fire, new Color(0.92f, 0.36f, 0.14f)))
                    {
                        fireDef = fire;
                        firePrefabId = (string)mPrefabId.Invoke(fire, null); // 1.5.0: Tooltip erkennt das Item am Prefab
                    }
                    else log.LogWarning("Aura " + FireId + " nicht sauber im PoV-Katalog.");
                }
                for (int i = 0; i < Looks.Length; i++)
                {
                    lookById[Looks[i].Id] = i;
                    LookRadiusKeys[i] = StableHash("senfdeckel.auralook.r" + i);
                }
                ok = true;
            }
            catch (Exception e)
            {
                Fail("Gems anlegen", e);
            }
            return ok;
        }

        // 2.0.0 (PoV 7): Schneiden nach Charakterlevel. PoV prueft GemDef.Level live in GemCut.WhyNot und zeigt die Stufe im
        // Schneide-Fenster; ein BossKey gilt dort zusaetzlich, unsere Gems haben keinen mehr. Stufen auf PoVs Biom-Leiter
        // (GemCatalog.CutLadder): 3, 8, 14 Wiesen; 20, 30 Schwarzwald; 45, 60 Sumpf; 80 Berge; 90, 100, 115, 125 Ebenen
        // (Zuordnung aus PoVs Boss-Gems abgeleitet: Eikthyr 14, Moder 80, Yagluth 100/115, Queen/Fader 125).
        // Frueher an einen Boss gebundene Gems stehen auf der letzten Stufe des Boss-Bioms, wie PoV es mit seinen macht.
        // 2.0.5 (Entscheidung des Nutzers 04.12.2026): Gems mit klarem PoV-Gegenstueck (gleiche Wirkung) stehen auf dessen Stufe
        // aus PoVs Tabelle GemCatalog.cutLevels (7.0.2); "[PoV-Gem]" nennt es. Gems ohne Gegenstueck behalten ihre Stufe, die schon
        // auf PoVs Leiter liegt. In Klammern die Stufe bis 2.0.4.
        static readonly Dictionary<string, int> CutLevels = new Dictionary<string, int>
        {
            // Auren 1.1.0 (bisher je ein Boss)
            { "senf-stamina-aura", 8 }, { "senf-life-aura", 20 }, { "senf-armour-aura", 45 }, { "senf-elemental-aura", 80 },
            { "senf-evasion-aura", 115 }, { "senf-eitr-aura", 125 }, { "senf-crit-aura", 125 },
            // Auren 1.4.0
            { "senf-carry-aura", 3 }, { "senf-haste-aura", 45 }, { "senf-slam-aura", 30 }, { "senf-attr-aura", 14 },
            { "senf-fire-aura", 30 }, { "senf-cold-aura", 30 }, { "senf-lightning-aura", 30 }, { "senf-spirit-aura", 30 },
            { "senf-poison-aura", 30 }, { "senf-blunt-aura", 30 }, { "senf-slash-aura", 30 }, { "senf-pierce-aura", 30 },
            { "senf-block-aura", 20 }, { "senf-rage-aura", 45 }, { "senf-dot-aura", 60 }, { "senf-onslaught-aura", 45 },
            { FireId, 45 },                       // [Plague Breath] (60)
            // Auren 1.6.0
            { "senf-tailwind-aura", 30 },         // [Wind at Heel] (8)
            { "senf-feast-aura", 45 }, { "senf-bramble-aura", 20 }, { "senf-dread-aura", 60 },
            { "senf-winter-aura", 115 },          // [Norns' Fetters: weniger Bewegungs- und Angriffstempo] (80)
            { "senf-thunder-aura", 14 },          // [Storm Crown: Blitz auf zufaelligen Gegner im Radius] (60)
            { "senf-hearth-aura", 45 }, { "senf-mead-aura", 14 }, { "senf-calm-aura", 30 },
            // Supports
            { "senf-kindled-will", 60 },          // [Heavy Word: mehr Wirkung, an Auren mehr Reserve] (30)
            { "senf-far-reach", 8 },              // [Wide Echo: groessere Flaeche] (14)
            { "senf-lingering-echo", 3 },         // [Long Seal: laengere Dauer] (20)
            { "senf-battle-hymn", 20 },
            { "senf-hair-trigger", 14 },          // [Thrifty Facet, Spiegelbild: Trigger ruhen kuerzer, kostet mehr] (45)
            { "senf-twin-echo", 45 },             // [Echoing Shaft: trifft noch einmal mit einem Anteil] (60)
            { "senf-narrow-focus", 8 },           // [Wide Echo, Spiegelbild] (30)
            { "senf-keen-facet", 45 },
            { "senf-frost-infusion", 60 },        // [Borrowed Flame: andere Schadensart] (30)
            { "senf-storm-infusion", 60 },        // [Borrowed Flame] (30)
            { "senf-afterburn", 45 },
            { "senf-thousand-edges", 45 },        // [Branching: mehr Geschosse, weniger Schaden] (60)
            { "senf-phantom-host", 45 },          // [Branching] (60)
            { "senf-quiet-mind", 14 },            // [Thrifty Facet: kostet weniger] (45)
            { "senf-tempered-facet", 90 },
            // Trigger
            { "senf-on-kill", 3 }, { "senf-when-struck", 8 }, { "senf-on-dodge", 14 }, { "senf-last-stand", 30 },
            { "senf-on-stagger", 20 },
            { "senf-kill-poisoned", 125 },        // [On Killing a Bleeding/Burning Enemy] (45)
            { "senf-kill-chilled", 125 },         // [dto.] (80)
            { "senf-kill-shocked", 125 },         // [dto.] (90)
            { "senf-on-cast", 45 }, { "senf-on-sneak", 14 }, { "senf-battle-rhythm", 60 },
            // Effekte
            { "senf-skyfall", 90 },               // [Comet] (30)
            { "senf-bog-breath", 45 },            // [Mire Bloom] (45)
            { "senf-fenrir-pup", 80 },            // [Night Brood: ruft kaempfende Tiere] (20)
            { "senf-ravens-cry", 30 },            // [War Banner: Verbuendete mehr Schaden] (30)
            { "senf-rune-ward", 20 },             // [Runeplate] (20)
            { "senf-blood-draught", 14 }, { "senf-eitr-siphon", 30 }, { "senf-swift-fury", 20 },
            { "senf-ymirs-rift", 30 },            // [Rending Line: Steinkamm am Boden entlang] (60)
            { "senf-hail-of-shafts", 45 },
            { "senf-einherjar-blades", 30 },      // [Blade Vortex] (80)
            { "senf-wraith-stars", 30 },          // [Fan of Knives] (30)
            { "senf-phantom-bows", 60 },
            // Flueche
            { "senf-curse-mark", 30 }, { "senf-curse-thirst", 45 }, { "senf-curse-grasp", 60 },
            // 2.2.0: neun Skill-Gems (Docs\SkillGems-2.2-Entwurf.md)
            { "senf-tech-ironfist", 14 },          // [Final Palm: Faust-Alternativangriff]
            { "senf-tech-mjolnir", 30 }, { "senf-freyas-touch", 20 }, { "senf-astrids-lead", 30 }, { "senf-ragnars-destiny", 30 },
            { "senf-odins-wrath", 60 }, { "senf-black-hole", 80 }, { "senf-curse-doom", 45 }, { "senf-curse-damnation", 60 },
            // 2.3.0 Stufe A (Docs\SkillGems-2.3-Entwurf.md, Spalte Stufe)
            { ThrudId, 45 }, { NiflId, 80 }, { MarkLoki, 30 }, { MarkUllr, 20 }, { MarkSkadi, 80 }, { MarkThor, 30 }, { ValkId, 20 }, { ForeId, 45 },
            { JotunnId, 60 }, { KissId, 45 }, { SwordAgeId, 60 }, { MantleId, 80 }, { SplinterId, 14 }, { RavensId, 30 }, { CutterId, 30 },
            { DeathSongId, 45 }, { ChantId, 30 },
            // >>> 2.3 Stufe B: CutLevels (nur zwischen diesen zwei Zeilen einfuegen)
            // 2.3.0 Stufe B (Docs\SkillGems-2.3-Entwurf.md, Spalte Stufe)
            { SkaldThunderId, 30 }, { SkaldIceId, 80 }, { SkaldAshId, 45 }, { GolemBergId, 80 }, { GolemMuspelId, 90 }, { GolemHrimId, 80 },
            { GolemEldingId, 100 }, { WightsId, 60 },
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: CutLevels (nur zwischen diesen zwei Zeilen einfuegen)
            { ThunderId, 30 }, { HraesId, 45 }, { GungnirId, 30 }, { FylgjaId, 20 }, { RimeEdgeId, 45 }, { SurtrId, 60 }, { HrimId, 80 }, { JokullId, 90 },
            { StarkadId, 45 },
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: CutLevels (nur zwischen diesen zwei Zeilen einfuegen)
            { GleipnirId, 20 }, { PoleId, 60 }, { RunestoneId, 90 },
            // <<< 2.3 Stufe D
        };
        const int CutLevelDefault = 14;

        // Freischaltung eines eigenen Gems: Stufe aus CutLevels (Schalter aus: 0 = sofort), kein Boss.
        static void Unlock(object def)
        {
            if (def == null) return;
            if (fDefBossKey != null) fDefBossKey.SetValue(def, null);
            if (fDefBossName != null) fDefBossName.SetValue(def, null);
            int level;
            if (!CutLevels.TryGetValue(defId(def), out level)) level = CutLevelDefault;
            if (fDefLevel != null) fDefLevel.SetValue(def, cfgCutLevels == null || cfgCutLevels.Value ? level : 0);
            // 2.3.0: Gems einer abgeschalteten Stufe lassen sich nicht schneiden (NotInDrops heisst bei PoV "nicht schneidbar")
            if (Tier23(defId(def)) > 0 && fDefNotInDrops != null) fDefNotInDrops.SetValue(def, !Tier23On(defId(def)));
        }

        // 1.4.2: Freischaltung nach einer Aenderung (z. B. Sync vom Server) neu setzen; PoV liest GemDef.Level live.
        static void ApplyUnlocks()
        {
            try
            {
                foreach (object d in supportByDef.Keys) Unlock(d);
                foreach (AuraSpec a in auraById.Values) Unlock(mCatFind.Invoke(null, new object[] { a.Id }));
                Unlock(fireDef);
                UnlockPackDefs(); // 1.6.0
            }
            catch (Exception e) { Fail("Freischaltung", e); }
        }

        // 1.4.2: Support-Aufschlaege aus der Config in PoVs Tunables-Knob "gem.<id>.upkeep" schreiben. GemDef.P, GemCatalog.Value,
        // Tooltip und ReservePostfix lesen ihn dort.
        static void ApplyUpkeep()
        {
            if (fTunById == null || fKnobBase == null || upkeepById.Count == 0) return;
            try
            {
                var table = fTunById.GetValue(null) as IDictionary;
                if (table == null) return;
                foreach (KeyValuePair<string, ConfigEntry<float>> kv in upkeepById)
                {
                    string key = "gem." + kv.Key + ".upkeep";
                    if (!table.Contains(key)) continue;
                    object knob = table[key];
                    if (knob != null) fKnobBase.SetValue(knob, Mathf.Max(0f, kv.Value.Value));
                }
            }
            catch (Exception e) { Fail("Support-Aufschlag", e); }
        }

        static string UnlockSummary()
        {
            return cfgCutLevels.Value ? "nach Charakterlevel (Stufen 3 bis 125)" : "sofort (Schneide-Level aus)";
        }

        static object MakeSupportDef(SupportSpec s)
        {
            object d = mCatS.Invoke(null, new object[] { s.Id, s.Name, Enum.ToObject(tTag, s.Accepts), s.Glyph, s.Text }); // Aura-Supports: BuffAura wie Inner Circle
            if (s.Benefit != null) mDefNum.Invoke(d, new object[] { s.Benefit, s.BenefitValue, s.BenefitPct });
            if (s.Drawback != null) mDefDrawback.Invoke(d, new object[] { s.Drawback, s.DrawbackValue, s.Drawback != "upkeep" }); // upkeep: feste Eitr (1.4.1)
            if (s.Extra != null) mDefNum.Invoke(d, new object[] { s.Extra, s.ExtraValue, s.ExtraPct }); // 1.6.0
            if (s.Kind == SupportKind.StarkadsFury) StarkadNums(d); // 2.3 Stufe C (additiv): interval und speed fuer den Text (Gems23C.cs)
            mDefNum.Invoke(d, new object[] { "capacity", 1f, false });
            if (fDefFlavor != null) fDefFlavor.SetValue(d, s.Flavor);
            Unlock(d); // 2.0.0: Schneide-Level
            return d;
        }

        // Stats und Subjects je Mod aufloesen; fehlt etwas in PoV, faellt nur dieser Mod weg (Warnung im Log).
        static void ResolveAuraMods(AuraSpec a)
        {
            int n = a.ModStats.Count;
            a.StatValues = new object[n];
            a.OverValues = new Array[n];
            for (int i = 0; i < n; i++)
            {
                try { a.StatValues[i] = StatOf(a.ModStats[i]); } // 2.2.0: alte und neue Attributnamen
                catch (Exception) { log.LogWarning("Aura " + a.Id + ": Stat " + a.ModStats[i] + " fehlt in PoV, dieser Teil wirkt nicht."); continue; }
                if (a.ModOvers[i] < 0) continue;
                if (tSubject == null || mModOver == null || !Enum.IsDefined(tSubject, a.ModOvers[i]))
                {
                    log.LogWarning("Aura " + a.Id + ": Subject " + a.ModOvers[i] + " (Mod.Over_) fehlt in PoV, dieser Teil wirkt nicht.");
                    a.StatValues[i] = null;
                    continue;
                }
                Array over = Array.CreateInstance(tSubject, 1);
                over.SetValue(Enum.ToObject(tSubject, a.ModOvers[i]), 0);
                a.OverValues[i] = over;
            }
            a.Works = false;
            for (int i = 0; i < n; i++) if (a.StatValues[i] != null && a.ModParams[i] >= 0) a.Works = true;
        }

        static object MakeAuraDef(AuraSpec a)
        {
            object d = mCatA.Invoke(null, new object[] { a.Id, a.Name, Enum.ToObject(tTag, a.Tags), a.Glyph, a.Text }); // Standard BuffAura | Area wie Rune Veil
            for (int i = 0; i < a.Params.Count; i++) mDefNum.Invoke(d, new object[] { a.Params[i], a.Values[i], a.Pcts[i] });
            if (!a.Params.Contains("radius")) mDefNum.Invoke(d, new object[] { "radius", 8f, false }); // 2.3.0 Stufe B: Herolde bringen ihren Radius mit
            mDefNum.Invoke(d, new object[] { "reserve-share", 0f, true }); // feste Reserve kommt aus ReservePostfix (1.4.1)
            mDefNum.Invoke(d, new object[] { "capacity", 3f, false }); // PoV setzt die Kapazitaet nur im eigenen Katalog-Aufbau
            MarkGrows(d, a.Grows); // 2.0.8
            if (fDefFlavor != null) fDefFlavor.SetValue(d, a.Flavor);
            Unlock(d);
            return d;
        }

        // 2.0.8 (Spieltest 05.12., Swift Steel/Swift Fury wuchsen nicht): PoVs GemCatalog.Value laesst Parameter mit Namen aus
        // GemCatalog.rankFree (speed, duration, cooldown, radius, count ...) nicht mit dem Rang wachsen, ausser sie stehen in
        // GemDef.Grows. Wirkwerte unter so einem Namen werden hier eingetragen; Dauer, Abklingzeit, Radius bleiben fest.
        static FieldInfo fDefGrows;
        static bool warnedGrows;

        static void MarkGrows(object def, IList<string> grows)
        {
            if (def == null || grows == null || grows.Count == 0) return;
            var set = fDefGrows != null ? fDefGrows.GetValue(def) as HashSet<string> : null;
            if (set == null)
            {
                if (!warnedGrows) log.LogWarning("PoVs GemDef.Grows fehlt: Swift Steel/Swift Fury wachsen im Tooltip nicht mit dem Rang.");
                warnedGrows = true;
                return;
            }
            foreach (string g in grows) set.Add(g);
        }

        // Feuer-Aura: Rolle Aura wie Plague Breath (Tags Damage|Area|Fire|Periodic), aus dem Uncut Effect Gem.
        // life/shield/int steigen mit Rang und Gem-Level (Strength bzw. GemCatalog.Value), der Selbstschaden bleibt fest.
        static object MakeFireDef()
        {
            string text = "Engulfs you in fire. Enemies within {radius} m take fire damage per second equal to {life} of your maximum " +
                          "health plus {shield} of your maximum energy shield, increased by {int} per 10 Intelligence. It can critically " +
                          "strike. You burn for " + Num(FireBurn * 100f) + "% of your maximum health per second, but never below 1 health. " +
                          "Energy shield is not affected.";
            object d = mCatA.Invoke(null, new object[] { FireId, FireName, Enum.ToObject(tTag, FireTags), "v2:fire", text });
            mDefNum.Invoke(d, new object[] { "life", FireLife, true });
            mDefNum.Invoke(d, new object[] { "shield", FireShield, true });
            mDefNum.Invoke(d, new object[] { "int", FireIntPer10, true });
            mDefNum.Invoke(d, new object[] { "burn", FireBurn, true });
            mDefNum.Invoke(d, new object[] { "radius", FireRadius, false });
            mDefNum.Invoke(d, new object[] { "reserve-share", 0f, true }); // feste Reserve kommt aus ReservePostfix (1.4.1)
            mDefNum.Invoke(d, new object[] { "capacity", FireCapacity, false });
            if (fDefFlavor != null) fDefFlavor.SetValue(d, "The pyre does not ask what it burns.");
            Unlock(d);
            return d;
        }

        // 2.0.0: einen neuen Gem bei PoV anmelden, wie Valheiman.Api.Gems.Register es intern tut (GemCatalog.Register: Finish,
        // Liste All, Nachschlage-Tabellen neu, Waffen-Zuordnung, Knobs ueber Tunables.AddLate, Items ueber GemItems.MakeLate).
        static bool CatalogAdd(object def)
        {
            string id = defId(def);
            try
            {
                var args = new object[] { def, null };
                if ((bool)mCatRegister.Invoke(null, args)) { registered++; return true; }
                registerFailed.Add(id + " (" + (args[1] ?? "?") + ")");
            }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                registerFailed.Add(id + " (" + inner.GetType().Name + ": " + inner.Message + ")");
            }
            return false;
        }

        // Farbe und Icon-Schluessel eines angemeldeten Gems setzen und pruefen, dass PoV ihn findet (Find/OfPrefab/All).
        static bool Register(object def, Color colour)
        {
            string id = defId(def);
            string prefab = (string)mPrefabId.Invoke(def, null);
            if (fDefTint != null) { try { fDefTint.SetValue(def, (Color?)colour); } catch (Exception) { } }
            var colours = fCatColours != null ? fCatColours.GetValue(null) as IDictionary : null;
            if (colours != null) colours[id] = colour;
            iconKeys["item:" + prefab] = "item_" + id + ".png";
            iconKeys["gemhex:" + id] = "hex_" + id + ".png";
            var all = mCatAllGet.Invoke(null, null) as IList;
            bool inAll = all != null && all.Contains(def);
            return inAll && mCatFind.Invoke(null, new object[] { id }) == def && mCatOfPrefab.Invoke(null, new object[] { prefab }) == def;
        }

        // GemDef.P(x) liest Tunables.Of("gem.<id>.<x>"); die Tabelle baut PoV einmal aus dem Katalog. Fehlende Werte nachtragen.
        static void RegisterKnobs(object def)
        {
            var table = fTunById.GetValue(null) as IDictionary;
            var pars = fDefParams.GetValue(def) as IEnumerable;
            var pct = fDefPct.GetValue(def) as IDictionary;
            if (table == null || pars == null) return;
            string id = defId(def), name = (string)fDefName.GetValue(def);
            foreach (object o in pars)
            {
                var kv = (KeyValuePair<string, float>)o;
                string key = "gem." + id + "." + kv.Key;
                if (table.Contains(key)) continue;
                bool p = pct != null && pct.Contains(kv.Key) && (bool)pct[kv.Key];
                table[key] = cKnob.Invoke(new object[] { key, Enum.ToObject(tStat, 565), "Skill gem " + name + ": " + kv.Key, kv.Value, p, null });
            }
        }

        // 1.6.0: Auren aus dem Uncut Aura Gem (2.0.0: der Kapazitaets-Gem aus dem Uncut Effect Gem ist weg)
        static void OpensPostfix(string uncut, object g, ref bool __result)
        {
            if (UnifiedOpens(uncut, g, ref __result)) return; // 2.0.7
            OpensAura(uncut, g, ref __result);
        }

        // Support-Regeln: Lingering Echo und Battle Hymn wirken nur ueber GemAuras.Buff, also nur an Buff-Auren.
        static void SupportsPostfix(object __0, object __1, ref bool __result)
        {
            if (__0 == null || __1 == null) return;
            try
            {
                SupportSpec s;
                bool ours = supportByDef.TryGetValue(__0, out s);
                // 1.6.0: Quiet Mind und Tempered Facet passen an jede Aura (PoVs, eigene, Zonen, Feuer), an nichts sonst
                if (ours && s.AnyAura) { __result = fDefRole != null && Convert.ToInt32(fDefRole.GetValue(__1)) == RoleAura; return; }
                // Feuer-Aura (ohne BuffAura-Tag): Kindled Will (mehr Wirkung = mehr Schaden) und Far Reach (Radius) passen, die
                // beiden Buff-Supports nicht. PoVs eigene Supports entscheidet PoV ueber die Tags.
                if (ours && fireDef != null && ReferenceEquals(__1, fireDef)) { __result = s.Kind == SupportKind.Effect || s.Kind == SupportKind.Reach; return; }
                // 2.3.0: Splintering Blow, Twin Ravens, Thread-Cutter nach den Tags des Ziels (Requires/Refuses prueft PoV nur bei Supports mit Zeilen)
                if (ours && s.Kind >= SupportKind.SplinteringBlow)
                { __result = fDefTags != null && fDefRole != null && Convert.ToInt32(fDefRole.GetValue(__1)) != RoleAura &&
                             Fits23(s.Kind - SupportKind.SplinteringBlow, Convert.ToInt64(fDefTags.GetValue(__1))) &&
                             !(s.Kind == SupportKind.TwinRavens && NoFork23(__1)); return; }
                // 1.6.0 Stufe 5: Thousand Edges nur an Wraith Stars und Einherjar Blades, Phantom Host nur an Phantom Bows
                if (ours && (s.Kind == SupportKind.ThousandEdges || s.Kind == SupportKind.PhantomHost))
                { string tid = defId(__1); __result = s.Kind == SupportKind.ThousandEdges ? tid == StarsId || tid == BladesId : tid == BowsId; return; }
                // 1.6.0: Effekt-Supports nur an Effekte (Rolle 1), nicht an Auren oder Trigger
                // 2.0.7: auch an PoV-7-Techniken/Gifts (Rolle 4/5), soweit die Wirkung ueber Treffer laeuft (EffectSupportFits)
                if (ours && s.ForEffects) { __result = __result && fDefRole != null && EffectSupportFits((int)s.Kind, Convert.ToInt32(fDefRole.GetValue(__1))); return; }
                string target = defId(__1);
                AuraSpec za;
                // 1.6.0: Zonen-Auren (ohne PoV-Buff): Kindled Will und Far Reach passen, Lingering Echo und Battle Hymn nicht
                if (ours && target != null && auraById.TryGetValue(target, out za) && za.Zone != ZoneKind.None)
                { __result = s.Kind == SupportKind.Effect || (s.Kind == SupportKind.Reach && za.Zone != ZoneKind.Mantle); return; } // 2.3.0: Rime Mantle hat keinen Radius
                if (!__result) return;
                if (!ours || (s.Kind != SupportKind.Linger && s.Kind != SupportKind.Hymn)) return;
                __result = target != null && (auraById.ContainsKey(target) || povBuffAuras.Contains(target));
            }
            catch (Exception e) { Fail("Support-Regeln", e); }
        }

        // Werte der eigenen Supports auf eine Aura: wie PoVs eigene Supports ueber SupportMods.
        static void SupportOnPostfix(object __0, object __result)
        {
            if (__0 == null || __result == null || supportByDef.Count == 0) return;
            try
            {
                object d = giDef(__0);
                SupportSpec s;
                if (d == null || !supportByDef.TryGetValue(d, out s)) return;
                int rank = EffRank(__0);
                float benefit = s.Benefit != null ? SupportValue(d, s.Benefit, rank) : 0f;
                float drawback = s.Drawback != null ? SupportValue(d, s.Drawback, rank) : 0f;
                switch (s.Kind)
                {
                    // 1.4.1: der Eitr-Aufschlag (upkeep) ist fest und kommt in ReservePostfix dazu, nicht mehr ueber CostMore
                    case SupportKind.Effect:
                        fEffectInc.SetValue(__result, (float)fEffectInc.GetValue(__result) + benefit);
                        break;
                    case SupportKind.Reach:
                        fAreaInc.SetValue(__result, (float)fAreaInc.GetValue(__result) + benefit);
                        break;
                    case SupportKind.Linger: // Haltezeit im BuffPrefix
                        fEffectInc.SetValue(__result, (float)fEffectInc.GetValue(__result) - drawback);
                        break;
                    case SupportKind.Hymn: // Bewegungstempo im BuffPrefix
                    case SupportKind.QuietMind: // 1.6.0: Reserve im ReservePostfix
                    case SupportKind.Tempered: // 1.6.0: Hoechstlevel ueber UpdateTempered
                        break;
                    default: // 1.6.0: Effekt-Supports
                        PackSupportOn(s, benefit, drawback, __result);
                        break;
                }
            }
            catch (Exception e) { Fail("Support", e); }
        }

        // PoVs Wert-Funktion: Vorteile steigen mit dem Rang (Rank), Nachteile werden schwaecher (Soften).
        static float SupportValue(object def, string param, int rank)
        {
            return Convert.ToSingle(mCatValue.Invoke(null, new object[] { def, param, rank }));
        }

        // 2.3.2 (Entscheidung des Nutzers 06.12.2026): Battle Hymn unterstuetzt nur eine Aura. Die Ziele je Support waehlt Gem Rows;
        // haengt ein Battle Hymn trotzdem an mehreren arbeitenden Auren, gibt nur die mit dem kleinsten Zellnamen das Bewegungstempo.
        // cells: Zellen aller arbeitenden Knoten, die diesen Support tragen; mine: die Zelle der Aura, die gerade pulst.
        internal static bool HymnFirst(List<string> cells, string mine)
        {
            if (mine == null || cells == null || !cells.Contains(mine)) return true; // unbekannt: wie bis 2.3.1
            foreach (string c in cells) if (string.CompareOrdinal(c, mine) < 0) return false;
            return true;
        }

        static bool HymnHere(object hymnNode, object auraNode)
        {
            try
            {
                object scheme = mSchemeGet != null ? mSchemeGet.Invoke(null, null) : null;
                var nodes = scheme != null && fSchemeNodes != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
                if (nodes == null) return true;
                var cells = new List<string>();
                string mine = null;
                foreach (DictionaryEntry kv in nodes)
                {
                    object n = kv.Value;
                    if (n == null || Convert.ToInt32(fNodeState.GetValue(n)) != StateWorking) continue;
                    var sups = fNodeSupports.GetValue(n) as IList;
                    if (sups == null) continue;
                    bool has = false;
                    foreach (object x in sups) if (ReferenceEquals(x, hymnNode)) { has = true; break; }
                    if (!has) continue;
                    string key = Convert.ToString(kv.Key);
                    cells.Add(key);
                    if (ReferenceEquals(n, auraNode)) mine = key;
                }
                return HymnFirst(cells, mine);
            }
            catch (Exception) { return true; }
        }

        // Lingering Echo (laengere Haltezeit) und Battle Hymn (zusaetzlicher Mod) auf jeden Buff einer unterstuetzten Aura.
        // Ruft Buff mit den geaenderten Werten selbst auf (Sperre gegen Wiedereintritt) und laesst das Original dann aus.
        static bool BuffPrefix(Player __0, object __1, float __2, float __3, object __4)
        {
            if (inBuff || __1 == null || supportByDef.Count == 0) return true;
            try
            {
                var sups = fNodeSupports.GetValue(__1) as IList;
                if (sups == null || sups.Count == 0) return true;
                float linger = 0f, move = 0f;
                foreach (object sn in sups)
                {
                    if (sn == null || Convert.ToInt32(fNodeState.GetValue(sn)) != StateWorking) continue;
                    object gi = nodeGem(sn);
                    object d = gi != null ? giDef(gi) : null;
                    SupportSpec s;
                    if (d == null || !supportByDef.TryGetValue(d, out s)) continue;
                    if (s.Kind == SupportKind.Linger) linger = Mathf.Max(linger, SupportValue(d, s.Benefit, EffRank(gi)));
                    else if (s.Kind == SupportKind.Hymn && HymnHere(sn, __1)) move += SupportValue(d, s.Benefit, EffRank(gi));
                }
                if (!(linger > 0f) && !(move > 0f)) return true;

                object mods = __4;
                if (move > 0f)
                {
                    // wie der Aura-Wert: Aura-Wirkung (Baum, Supports) ohne den Rang der Aura selbst
                    object auraGem = nodeGem(__1);
                    float rankFactor = auraGem != null ? Convert.ToSingle(mRank.Invoke(null, new object[] { 1f, EffRank(auraGem) })) : 1f;
                    float strength = Convert.ToSingle(mAuraStrength.Invoke(null, new[] { __1 })) / Mathf.Max(0.01f, rankFactor);
                    Array old = __4 as Array;
                    int n = old != null ? old.Length : 0;
                    Array grown = Array.CreateInstance(tMod, n + 1);
                    if (old != null) Array.Copy(old, grown, n);
                    grown.SetValue(cMod.Invoke(new object[] { moveStat, move * Mathf.Max(0f, strength), false }), n);
                    mods = grown;
                }
                inBuff = true;
                try { mBuff.Invoke(null, new object[] { __0, __1, __2, Mathf.Max(__3, linger), mods }); }
                finally { inBuff = false; }
                return false;
            }
            catch (Exception e) { Fail("Aura-Support", e); return true; }
        }

        // 2.0.0: Den Kapazitaets-Gem senf-capacity gibt es nicht mehr (Entscheidung des Nutzers 04.12.2026: "den Kapazitaets
        // gem kannst du einfach entfernen"; das neue Gem-Reihen-Board schaltet PoVs Kapazitaet ab). Kein Postfix mehr auf
        // GemPlayer.Capacity und GemPlayer.Validate.
        static void ResolvePostfix(object __result)
        {
            if (!inTrial) { raiseCheck = true; hairDirty = true; } // 1.5.0: angehaltene Gems pruefen; 1.6.0: Hair Trigger neu zuordnen
            if (!inTrial && __result != null && temperDef != null)
            {
                try { UpdateTempered(fSchemeNodes.GetValue(__result) as IDictionary); } // 1.6.0: Tempered Facet
                catch (Exception e) { Fail("Tempered Facet", e); }
            }
        }

        // ---------------------------------------------------------------- Teil 3: Auren und Icons

        // Nach PoVs eigenem Puls: fuer jede wirkende eigene Aura Buff(me, node, Radius, hold, Mod[]) wie bei Rune Veil, die
        // Feuer-Aura wie Plague Breath; danach die eigene Optik (Maske + Radien) im ZDO des Spielers veroeffentlichen.
        static void PulsePostfix(Player me)
        {
            if (me == null || (auraById.Count == 0 && fireDef == null)) return;
            long mask = 0L;
            for (int i = 0; i < lookWant.Length; i++) lookWant[i] = 0f;
            ZonesBegin(); // 1.6.0
            try
            {
                object scheme = mSchemeGet.Invoke(null, null);
                bool over = scheme == null || (bool)mOverCap.Invoke(scheme, null); // PoV bricht bei Ueberkapazitaet ebenso ab
                var working = over ? null : mWorking.Invoke(null, null) as IEnumerable;
                if (working != null)
                {
                    float pulse = -1f;
                    foreach (object node in working)
                    {
                        object gi = node != null ? nodeGem(node) : null;
                        object def = gi != null ? giDef(gi) : null;
                        if (def == null) continue;
                        string id = defId(def);
                        AuraSpec a = null;
                        bool fire = fireDef != null && ReferenceEquals(def, fireDef);
                        if (!fire && (id == null || !auraById.TryGetValue(id, out a))) continue;
                        if (pulse < 0f) pulse = Mathf.Max(0.1f, Convert.ToSingle(mTunOf.Invoke(null, new object[] { "gem.board.aura-pulse" })));
                        float radius = Convert.ToSingle(mAuraRadius.Invoke(null, new[] { node }));
                        if (fire) FirePulse(me, node, def, radius, pulse);
                        else if (a.Works)
                        {
                            float strength = Convert.ToSingle(mAuraStrength.Invoke(null, new[] { node }));
                            var list = new List<object>(a.ModStats.Count);
                            for (int m = 0; m < a.ModStats.Count; m++)
                            {
                                if (a.StatValues[m] == null || a.ModParams[m] < 0) continue;
                                float value = AuraNow(def, a.Params[a.ModParams[m]], strength); // 2.0.10: dieselbe Formel wie der Tooltip
                                if (a.ModNegs[m]) value = -value;
                                list.Add(a.OverValues[m] != null ? mModOver.Invoke(null, new object[] { a.StatValues[m], value, a.OverValues[m] })
                                                                 : cMod.Invoke(new object[] { a.StatValues[m], value, false }));
                            }
                            Array mods = Array.CreateInstance(tMod, list.Count);
                            for (int m = 0; m < list.Count; m++) mods.SetValue(list[m], m);
                            mBuff.Invoke(null, new object[] { me, node, radius, pulse * 2.5f, mods });
                        }
                        else if (a.Zone != ZoneKind.None) ZonePulse(me, node, def, a, radius); // 1.6.0
                        int look;
                        if (looksOk && id != null && lookById.TryGetValue(id, out look) && !IsBearerOnly(node))
                        {
                            mask |= 1L << look;
                            lookWant[look] = Mathf.Max(lookWant[look], radius);
                        }
                    }
                }
            }
            catch (Exception e) { Fail("Aura", e); }
            ZonesPublish(me); // 1.6.0
            if (looksOk) PublishLooks(me, mask);
        }

        static bool IsBearerOnly(object node)
        {
            if (mBearerOnly == null) return false;
            try { return (bool)mBearerOnly.Invoke(null, new[] { node }); }
            catch (Exception) { return false; }
        }

        // Aura-Optik: mit eigener Optik zeichnet AuraLooks die eigenen IDs nicht (sonst doppelt); ohne eigene Optik nutzen die
        // Auren wie bis 1.2.3 den Ring einer PoV-Aura (AuraLooks kennt nur seine eigenen IDs).
        static bool LookPrefix(ref string gemId)
        {
            if (gemId == null) return true;
            if (looksOk && lookById.ContainsKey(gemId)) return false;
            AuraSpec a;
            if (auraById.TryGetValue(gemId, out a)) gemId = a.Look;
            return true;
        }

        // ---------------------------------------------------------------- Teil 5: Feuer-Aura

        // Ein Puls (Intervall "gem.board.aura-pulse"): Schaden an Feinden im Radius, dann der Selbstschaden des Traegers.
        // Grundschaden je Sekunde vor PoVs Skalierung: Anteil an max. Leben und max. ES, mehr je 10 Int, mal GemAuras.Strength
        // (Rang, Level, Auren-Wirkung, Kindled Will). Gemeinsam fuer den Puls und den Tooltip (1.5.0).
        static float FireBasePerSec(Player me, object node, object def, out object own)
        {
            int rank = giRank(nodeGem(node));
            float maxHp = me.GetMaxHealth();
            float shield = 0f;
            if (mShieldMax != null && (mShieldOn == null || (bool)mShieldOn.Invoke(null, null)))
                shield = Mathf.Max(0f, Convert.ToSingle(mShieldMax.Invoke(null, null)));
            own = mCastOwn.Invoke(null, new[] { node });
            float intel = own != null ? Mathf.Max(0f, Convert.ToSingle(mStatGet.Invoke(own, new[] { intStat }))) : 0f;
            float strength = Convert.ToSingle(mAuraStrength.Invoke(null, new[] { node }));
            float perSec = Convert.ToSingle(mDefP.Invoke(def, new object[] { "life" })) * maxHp +
                           Convert.ToSingle(mDefP.Invoke(def, new object[] { "shield" })) * shield;
            float intPer10 = mCatValue != null ? Convert.ToSingle(mCatValue.Invoke(null, new object[] { def, "int", rank }))
                                               : Convert.ToSingle(mDefP.Invoke(def, new object[] { "int" }));
            perSec *= 1f + intPer10 * intel / 10f;
            return perSec * strength;
        }

        // PoVs Skalierung wie bei Plague Breath (Schaden %, Feuer, DoT, mehr Schaden) auf einen Feuerbetrag.
        static HitData.DamageTypes FireScaled(float amount, object node)
        {
            var dt = new HitData.DamageTypes();
            dt.m_fire = amount;
            object[] args = { dt, node };
            mPeriodic.Invoke(null, args);
            return (HitData.DamageTypes)args[0];
        }

        // PoVs Krit-Rechnung fuer den Gem (ohne Treffer: Gem-Basis x erhoehte Krit-Chance des Spielers).
        static void FireCrit(object def, object own, out float chance, out float mult)
        {
            chance = 0f;
            mult = 1f;
            if (mCritWeapon == null || own == null) return;
            object profile = mCastProfile.Invoke(null, new[] { def });
            object scope = mCastScope.Invoke(null, new[] { def });
            chance = Mathf.Clamp01(Convert.ToSingle(mCritWeapon.Invoke(null, new[] { profile, own, scope })));
            float bonus = Convert.ToSingle(mCritBonus.Invoke(null, new[] { profile, own, scope, false, scope }));
            mult = Mathf.Max(1f, Convert.ToSingle(mCritScale.Invoke(null, new object[] { 1f, bonus })));
        }

        static void FirePulse(Player me, object node, object def, float radius, float pulse)
        {
            if (me.IsDead()) return;
            try
            {
                object own;
                float amount = FireBasePerSec(me, node, def, out own) * pulse;
                float maxHp = me.GetMaxHealth();
                if (amount > 0f)
                {
                    HitData.DamageTypes dt = FireScaled(amount, node);
                    float chance, mult;
                    FireCrit(def, own, out chance, out mult);
                    var near = mEnemiesNear.Invoke(null, new object[] { me.transform.position, radius, me }) as IList;
                    if (near != null && near.Count > 0)
                    {
                        var targets = new List<Character>(near.Count);
                        foreach (object o in near) { var c = o as Character; if (c != null && !(c is Player) && !c.IsTamed()) targets.Add(c); }
                        foreach (Character c in targets)
                        {
                            HitData.DamageTypes hit = dt;
                            if (chance > 0f && UnityEngine.Random.value < chance)
                            {
                                hit.Modify(mult);
                                if (mMarkCrit != null) { try { mMarkCrit.Invoke(null, new object[] { c }); } catch (Exception) { } }
                            }
                            mDealPeriodic.Invoke(null, PadArgs(mDealPeriodic, new object[] { c, me, hit, HitData.HitType.Burning }));
                        }
                    }
                }
                // Selbstschaden direkt am Leben (am Energy Shield vorbei), nie unter 1 Leben
                float burn = Convert.ToSingle(mDefP.Invoke(def, new object[] { "burn" })) * maxHp * pulse;
                float hp = me.GetHealth();
                if (burn > 0f && hp > 1f) me.SetHealth(Mathf.Max(1f, hp - burn));
            }
            catch (Exception e) { Fail("Feuer-Aura", e); }
        }

        // 1.5.0: Tooltip von Living Pyre wie bei Waffen: Schaden je Sekunde nach Schadensart, Krit und Selbstschaden, gerechnet wie
        // der echte Puls aus den aktuellen Werten des Traegers. Live nur fuer einen Gem auf dem Board, denn Strength (Rang, Level,
        // Auren-Wirkung, Kindled Will), Int und PoVs Skalierung haengen am Board-Knoten.
        static void FireRows(ItemDrop.ItemData item, List<string> rows)
        {
            Player me = Player.m_localPlayer;
            if (me == null || mSchemeGet == null || mOverCap == null || mPeriodic == null) return;
            try
            {
                string iid = ItemIid(item);
                object node = null;
                bool active = false;
                object scheme = mSchemeGet.Invoke(null, null);
                var nodes = scheme != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
                if (iid != null && nodes != null)
                    foreach (object n in nodes.Values)
                    {
                        object gi = n != null ? nodeGem(n) : null;
                        if (gi == null || giIid(gi) != iid) continue;
                        node = n;
                        active = Convert.ToInt32(fNodeState.GetValue(n)) == StateWorking && !(bool)mOverCap.Invoke(scheme, null);
                        break;
                    }
                if (node == null)
                {
                    rows.Add("<color=#B0B0B0>Damage per second shows while it is on your gem board.</color>");
                    return;
                }
                object own;
                HitData.DamageTypes dt = FireScaled(FireBasePerSec(me, node, fireDef, out own), node);
                float chance, mult;
                FireCrit(fireDef, own, out chance, out mult);
                var sb = new StringBuilder();
                float total = 0f;
                AddDamage(sb, "Fire", dt.m_fire, ref total);
                AddDamage(sb, "Frost", dt.m_frost, ref total);
                AddDamage(sb, "Lightning", dt.m_lightning, ref total);
                AddDamage(sb, "Poison", dt.m_poison, ref total);
                AddDamage(sb, "Spirit", dt.m_spirit, ref total);
                AddDamage(sb, "Blunt", dt.m_blunt, ref total);
                AddDamage(sb, "Slash", dt.m_slash, ref total);
                AddDamage(sb, "Pierce", dt.m_pierce, ref total);
                if (sb.Length == 0) sb.Append("Fire 0");
                rows.Add("<color=#FF9A40>Damage per second: " + sb + "</color>" + (active ? "" : " <color=#B0B0B0>(not active right now)</color>"));
                if (chance > 0f)
                    rows.Add("<color=#FF9A40>Critical: " + Num(Mathf.Round(chance * 1000f) / 10f) + "% chance, x" + Num(Mathf.Round(mult * 100f) / 100f) +
                             " damage · average " + Dmg(total * (1f + chance * (mult - 1f))) + " per second</color>");
                float burn = Convert.ToSingle(mDefP.Invoke(fireDef, new object[] { "burn" })) * me.GetMaxHealth();
                rows.Add("<color=#FF9A40>Burns you: " + Dmg(burn) + " health per second, never below 1 (energy shield untouched)</color>");
            }
            catch (Exception e) { Fail("Feuer-Tooltip", e); }
        }

        static void AddDamage(StringBuilder sb, string type, float v, ref float total)
        {
            if (!(v > 0.01f)) return;
            if (sb.Length > 0) sb.Append(" · ");
            sb.Append(type).Append(' ').Append(Dmg(v));
            total += v;
        }

        static string Dmg(float v) { return v >= 10f ? Mathf.RoundToInt(v).ToString(Inv) : Num(Mathf.Round(v * 10f) / 10f); }

        // ---------------------------------------------------------------- Teil 5: eigene Aura-Optik

        // Besitzer: Maske und Radien wie PoVs AuraLooks.Publish, nur bei Aenderung schreiben.
        static void PublishLooks(Player me, long mask)
        {
            ZDO zdo = charZdo(me);
            if (zdo == null) return;
            bool changed = mask != lookSentMask || !ReferenceEquals(me, lookSentFor);
            for (int i = 0; i < Looks.Length && !changed; i++)
                if ((mask & (1L << i)) != 0 && Mathf.Abs(lookWant[i] - lookSent[i]) >= 0.05f) changed = true;
            if (!changed) return;
            for (int i = 0; i < Looks.Length; i++)
                if ((mask & (1L << i)) != 0) { zdo.Set(LookRadiusKeys[i], lookWant[i]); lookSent[i] = lookWant[i]; }
            zdo.Set(LookMaskKey, unchecked((int)(mask & 0xFFFFFFFFL)), false);
            zdo.Set(LookMaskKey2, unchecked((int)(mask >> 32)), false);
            lookSentMask = mask;
            lookSentFor = me;
        }

        // Alle Spieler: nach PoVs AuraLooks.Tick die eigenen Looks zeichnen (gleiche Regeln: 70 m um die Kamera, tot = aus,
        // ausblenden bis die letzten Partikel verglueht sind, dann zurueck in den Vorrat).
        static void LooksTickPostfix()
        {
            if (!looksOk || looksBroken || ZNet.instance == null) return;
            try
            {
                if (!looksBuilt)
                {
                    looksBuilt = true;
                    if (!BuildLooks()) { looksBroken = true; looksOk = false; log.LogWarning("Eigene Aura-Optik nicht gebaut, Rueckfall auf PoV-Ringe."); return; }
                }
                float dt = Time.deltaTime;
                GameCamera cam = GameCamera.instance;
                liveRigs.Clear();
                foreach (Player p in Player.GetAllPlayers())
                {
                    ZDO zdo = p != null ? charZdo(p) : null;
                    if (zdo == null) continue;
                    long mask = p.IsDead() ? 0L : ((long)(uint)zdo.GetInt(LookMaskKey, 0) | ((long)zdo.GetInt(LookMaskKey2, 0) << 32));
                    long baseKey = (long)p.GetInstanceID() << 8;
                    if (mask == 0L && !HasRigs(baseKey)) continue;
                    if (cam != null && (cam.transform.position - p.transform.position).sqrMagnitude >= 4900f) mask = 0L;
                    Vector3 pos = p.transform.position;
                    bool flat;
                    float ground = groundUnder(pos, out flat);
                    bool aloft = (zdo.GetInt(povMaskKey, 0) & povAloftBit) != 0; // 2.4.4: Bit aus PoV gelesen (AloftBitOf)
                    for (int i = 0; i < Looks.Length; i++)
                    {
                        bool on = (mask & (1L << i)) != 0;
                        float radius = on ? zdo.GetFloat(LookRadiusKeys[i], 0f) : 0f;
                        if (radius <= 0.1f) on = false;
                        long key = baseKey + i;
                        object rig;
                        ownRigs.TryGetValue(key, out rig);
                        if (!on && rig == null) continue;
                        if (rig == null)
                        {
                            rig = TakeRig(i);
                            if (rig == null) continue;
                            ownRigs[key] = rig;
                            rigSetAlpha(rig, 0f); rigSetGroundY(rig, ground); rigSetRadius(rig, radius); rigSetRoll(rig, 0); rigSetHeights(rig, false);
                        }
                        rigSetLive(rig, true);
                        rigSetOn(rig, on);
                        rigUpdate(rig, p, on, radius, aloft, pos, flat, ground, dt);
                        if (!on && Time.time - rigOffAt(rig) > rigMaxLife(rig)) continue;
                        liveRigs.Add(key);
                    }
                }
                goneRigs.Clear();
                foreach (KeyValuePair<long, object> kv in ownRigs) if (!liveRigs.Contains(kv.Key)) goneRigs.Add(kv.Key);
                for (int i = 0; i < goneRigs.Count; i++)
                {
                    object rig = ownRigs[goneRigs[i]];
                    ownRigs.Remove(goneRigs[i]);
                    ReleaseRig(rig, (int)(goneRigs[i] & 0xFF));
                }
            }
            catch (Exception e)
            {
                looksBroken = true;
                Fail("Aura-Optik", e);
            }
        }

        // Gleiche Rechnung wie Valheims GetStableHashCode (die Erweiterung braucht beim Bauen eine weitere Assembly).
        static int StableHash(string s)
        {
            unchecked
            {
                int h1 = 5381, h2 = 5381;
                for (int i = 0; i < s.Length; i += 2)
                {
                    h1 = ((h1 << 5) + h1) ^ s[i];
                    if (i == s.Length - 1) break;
                    h2 = ((h2 << 5) + h2) ^ s[i + 1];
                }
                return h1 + h2 * 1566083941;
            }
        }

        static bool HasRigs(long baseKey)
        {
            for (int i = 0; i < Looks.Length; i++) if (ownRigs.ContainsKey(baseKey + i)) return true;
            return false;
        }

        // Klont PoVs Looks (Kind = LookSpec.Base) und faerbt Rand, Licht und Partikel in die Farbe der Aura um.
        static bool BuildLooks()
        {
            var pov = fLooksArr.GetValue(null) as Array;
            if (pov == null) return false;
            povMaskKey = (int)fPovMaskKey.GetValue(null);
            FieldInfo fKind = PovField(tLook, "Kind"), fLayers = PovField(tLook, "Layers");
            ownLooks = new object[Looks.Length];
            rigPool = new Stack<object>[Looks.Length];
            for (int i = 0; i < Looks.Length; i++)
            {
                object src = null;
                foreach (object l in pov) if (l != null && Convert.ToInt32(fKind.GetValue(l)) == Looks[i].Base) { src = l; break; }
                if (src == null) return false;
                object look = Clone(src);
                Color target = Looks[i].Colour;
                var layers = new List<object>();
                var srcLayers = fLayers.GetValue(src) as Array;
                if (srcLayers != null)
                    foreach (object ly in srcLayers)
                    {
                        object c = Clone(ly);
                        SetF(c, "Tint", Recolour((Color)GetF(c, "Tint"), target, 0.6f));
                        if (Looks[i].Caps != 1f)
                        {
                            int min = Mathf.Max(1, Mathf.RoundToInt((int)GetF(c, "Min") * Looks[i].Caps));
                            SetF(c, "Min", min);
                            SetF(c, "Cap", Mathf.Max(min, Mathf.RoundToInt((int)GetF(c, "Cap") * Looks[i].Caps)));
                        }
                        layers.Add(c);
                    }
                Color col = target;
                col.a = ((Color)GetF(src, "Colour")).a;
                SetF(look, "Colour", col);
                SetF(look, "LampColour", Recolour((Color)GetF(src, "LampColour"), target, 0.6f));
                if (Looks[i].Extra == Extra.Pyre) AddFireLayers(look, layers);
                else if (Looks[i].Extra != Extra.None) AddExtraLayer(Looks[i].Extra, target, layers);
                Array arr = Array.CreateInstance(tLayer, layers.Count);
                for (int j = 0; j < layers.Count; j++) arr.SetValue(layers[j], j);
                fLayers.SetValue(look, arr);
                ownLooks[i] = look;
                rigPool[i] = new Stack<object>();
            }
            return true;
        }

        // Feuer: Flammen und Funken direkt am Koerper, gluehender Boden, warmes Licht (dazu Asche und Kohlen aus Retort).
        static void AddFireLayers(object look, List<object> layers)
        {
            layers.Add(NewLayer("pyre flames", 0, 1, 24, new Vector2(0.45f, 0.9f), new Vector2(0.3f, 0.62f), new Vector2(0.8f, 1.6f), 0.12f,
                                0.05f, 1.2f, 0f, 0.08f, 0.55f, false, false, new Color(1f, 0.48f, 0.1f, 0.9f), 0.12f, 0.55f));
            layers.Add(NewLayer("pyre sparks", 1, 1, 16, new Vector2(0.6f, 1.3f), new Vector2(0.035f, 0.08f), new Vector2(1.2f, 2.6f), 0.35f,
                                0.2f, 1.5f, 0f, 0.12f, 1f, false, false, new Color(1f, 0.78f, 0.32f, 1f), 0f, 0.5f));
            object ground = NewLayer("pyre ground", 0, 0, 12, new Vector2(2.5f, 4f), new Vector2(2.5f, 4f), Vector2.zero, 0f,
                                     0.06f, 0f, 0f, 0.8f, 1.15f, true, true, new Color(1f, 0.32f, 0.06f, 0.22f), 0f, 0f);
            SetF(ground, "PerM2", 0.05f);
            SetF(ground, "Min", 8);
            layers.Add(ground);
            SetF(look, "LampColour", new Color(1f, 0.45f, 0.12f));
            SetF(look, "LampIntensity", 1.3f);
        }

        // Schadensarten und Slam: eine eigene Partikel-Schicht je Art (Tex 0 Puff, 1 Dot, 2 Ring; Blend 0 Alpha, 1 Add).
        static void AddExtraLayer(Extra kind, Color c, List<object> layers)
        {
            object l = null;
            switch (kind)
            {
                case Extra.Embers: // aufsteigende Glut
                    l = NewLayer("embers", 1, 1, 20, V(1.6f, 3f), V(0.06f, 0.12f), V(0.25f, 0.6f), 0.06f, 0.1f, 0.6f, 0.15f, 0.95f, 1f,
                                 false, false, new Color(1f, 0.55f, 0.15f, 1f), 0f, 0.5f);
                    break;
                case Extra.Snow: // langsam fallende Flocken
                    l = NewLayer("snow", 1, 1, 24, V(3f, 5f), V(0.05f, 0.1f), V(-0.35f, -0.15f), 0.12f, 1.8f, 2.8f, 0f, 0.95f, 1f,
                                 false, false, new Color(0.9f, 0.97f, 1f, 0.9f), 0.2f, 0.4f);
                    break;
                case Extra.Static: // knisternde Funken am Kopf
                    l = NewLayer("static", 1, 1, 14, V(0.2f, 0.5f), V(0.03f, 0.06f), V(0.05f, 0.5f), 0.6f, 0f, 0f, 0f, 1f, 1f,
                                 false, false, new Color(1f, 0.97f, 0.6f, 1f), 0f, 0f);
                    SetF(l, "AtHead", true);
                    break;
                case Extra.Wisps: // langsam kreisende Geisterschleier
                    l = NewLayer("wisps", 0, 1, 10, V(2.5f, 4f), V(0.35f, 0.7f), V(0.15f, 0.35f), 0.08f, 0.2f, 1.2f, 0.1f, 0.9f, 1.3f,
                                 false, false, new Color(0.7f, 1f, 0.85f, 0.3f), 0.3f, 0.5f);
                    SetF(l, "Swirl", 0.3f);
                    break;
                case Extra.Bubbles: // Giftblasen wie bei Plague Breath
                    l = NewLayer("bubbles", 2, 1, 10, V(1.2f, 2.2f), V(0.14f, 0.28f), V(0.25f, 0.5f), 0.04f, 0.3f, 0.6f, 0f, 0.9f, 1.2f,
                                 false, false, new Color(0.8f, 1f, 0.35f, 0.85f), 0f, 0.7f);
                    break;
                case Extra.Grit: // hochspringende Splitter
                    l = NewLayer("grit", 1, 0, 18, V(1f, 2.2f), V(0.08f, 0.15f), V(0.3f, 0.9f), 0.15f, 0.05f, 0.3f, 0.5f, 1f, 1f,
                                 false, false, new Color(c.r, c.g, c.b, 0.9f), 0f, 0.4f);
                    break;
                case Extra.Glints: // kreisende Klingenblitze
                    l = NewLayer("glints", 1, 1, 16, V(0.4f, 0.9f), V(0.05f, 0.1f), V(-0.05f, 0.1f), 0.05f, 0.6f, 1.4f, 0.25f, 0.6f, 1f,
                                 false, false, new Color(0.95f, 0.97f, 1f, 1f), 0f, 0.5f);
                    SetF(l, "Swirl", 1.6f);
                    break;
                case Extra.Needles: // schnell steigende Nadeln
                    l = NewLayer("needles", 1, 1, 18, V(0.35f, 0.7f), V(0.03f, 0.06f), V(1.6f, 3.2f), 0.02f, 0.05f, 0.4f, 0.3f, 0.95f, 1f,
                                 false, false, new Color(1f, 0.45f, 0.5f, 1f), 0f, 0.4f);
                    break;
            }
            if (l != null) layers.Add(l);
        }

        static Vector2 V(float a, float b) { return new Vector2(a, b); }

        static object NewLayer(string name, int tex, int blend, int count, Vector2 life, Vector2 size, Vector2 up, float side, float lift,
                               float liftMax, float inner, float outer, float grow, bool scaleR, bool flat, Color tint, float fadeIn, float fadeOut)
        {
            object l = Activator.CreateInstance(tLayer, true);
            SetF(l, "Name", name); SetF(l, "Tex", tex); SetF(l, "Blend", blend);
            SetF(l, "PerM2", 0f); SetF(l, "Min", count); SetF(l, "Cap", count);
            SetF(l, "Life", life); SetF(l, "Size", size); SetF(l, "Up", up); SetF(l, "Side", side);
            SetF(l, "Lift", lift); SetF(l, "LiftMax", liftMax); SetF(l, "Inner", inner); SetF(l, "Outer", outer); SetF(l, "Edge", 0f);
            SetF(l, "Grow", grow); SetF(l, "Spin", 0.2f); SetF(l, "Rot", 30f); SetF(l, "ScaleR", scaleR); SetF(l, "Flat", flat);
            SetF(l, "Tint", tint);
            if (fadeIn > 0f) SetF(l, "FadeIn", fadeIn);
            if (fadeOut > 0f) SetF(l, "FadeOut", fadeOut);
            return l;
        }

        // Farbton und (anteilig) Saettigung des Ziels, Helligkeit und Alpha des Originals.
        static Color Recolour(Color c, Color target, float satMix)
        {
            float h, s, v, th, ts, tv;
            Color.RGBToHSV(c, out h, out s, out v);
            Color.RGBToHSV(target, out th, out ts, out tv);
            Color o = Color.HSVToRGB(th, Mathf.Lerp(s, ts, satMix), v);
            o.a = c.a;
            return o;
        }

        static readonly MethodInfo mMemberwiseClone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        static object Clone(object o) { return mMemberwiseClone.Invoke(o, null); }

        static object GetF(object o, string name) { return PovField(o.GetType(), name).GetValue(o); }

        static void SetF(object o, string name, object value)
        {
            FieldInfo f = PovField(o.GetType(), name);
            if (f == null) return; // aeltere/neuere PoV-Fassung ohne dieses Feld: Standardwert bleibt
            if (f.FieldType.IsEnum && value is int) value = Enum.ToObject(f.FieldType, value);
            f.SetValue(o, value);
        }

        // Rig wie AuraLooks.Make, aber mit eigenem Look und eigenem Vorrat (PoVs Vorrat ist nach Kind 0..8 aufgeteilt).
        static object TakeRig(int i)
        {
            while (rigPool[i].Count > 0)
            {
                object pooled = rigPool[i].Pop();
                var root = fRigRoot.GetValue(pooled) as GameObject;
                if (root != null) { root.SetActive(true); return pooled; }
            }
            object look = ownLooks[i];
            var go = new GameObject("PT_AuraLook_" + Looks[i].Id);
            UnityEngine.Object.DontDestroyOnLoad(go);
            Transform t = go.transform;
            object rig = Activator.CreateInstance(tRig, true);
            fRigLook.SetValue(rig, look);
            fRigRoot.SetValue(rig, go);
            fRigId.SetValue(rig, go.GetInstanceID());
            bool solid = (bool)GetF(look, "Solid");
            if ((float)GetF(look, "RimAlpha") > 0f)
            {
                fRigRim.SetValue(rig, MakeLine(t, true, solid));
                fRigSoft.SetValue(rig, MakeLine(t, true, solid));
                if ((float)GetF(look, "CoreAlpha") > 0f) fRigCore.SetValue(rig, MakeLine(t, true, false));
                if ((bool)GetF(look, "Wave")) fRigWave.SetValue(rig, MakeLine(t, true, solid));
                int arcs = (int)GetF(look, "Arcs");
                if (arcs > 0)
                {
                    Array a = Array.CreateInstance(fRigArcs.FieldType.GetElementType(), arcs);
                    for (int k = 0; k < arcs; k++) a.SetValue(MakeLine(t, false, solid), k);
                    fRigArcs.SetValue(rig, a);
                }
            }
            if ((bool)GetF(look, "Crown"))
            {
                Array c = Array.CreateInstance(fRigCrown.FieldType.GetElementType(), 3);
                for (int k = 0; k < 3; k++) c.SetValue(MakeLine(t, false, false), k);
                fRigCrown.SetValue(rig, c);
                fRigJitter.SetValue(rig, new float[3, 14]);
            }
            var layers = (Array)GetF(look, "Layers");
            Array ps = Array.CreateInstance(fRigPs.FieldType.GetElementType(), layers.Length);
            for (int k = 0; k < layers.Length; k++) ps.SetValue(mMakeParticles.Invoke(null, new[] { t, layers.GetValue(k) }), k);
            fRigPs.SetValue(rig, ps);
            fRigOwed.SetValue(rig, new float[layers.Length]);
            if ((float)GetF(look, "LampIntensity") > 0f)
            {
                var lampGo = new GameObject("lamp");
                lampGo.transform.SetParent(t, false);
                lampGo.transform.localPosition = Vector3.up * 1.1f;
                Light lamp = lampGo.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = (Color)GetF(look, "LampColour");
                lamp.shadows = LightShadows.None;
                lamp.intensity = 0f;
                fRigLamp.SetValue(rig, lamp);
            }
            return rig;
        }

        static object MakeLine(Transform t, bool loop, bool solid) { return mMakeLine.Invoke(null, new object[] { t, loop, solid }); }

        // Wie AuraLooks.Release: Partikel leeren, Linien und Licht aus, Objekt deaktivieren, zurueck in den Vorrat.
        static void ReleaseRig(object rig, int i)
        {
            try
            {
                var ps = fRigPs.GetValue(rig) as Array;
                if (ps != null) foreach (object o in ps) if (o != null && !(o is UnityEngine.Object && (UnityEngine.Object)o == null)) mPsClear.Invoke(o, new object[] { false });
                mHideRim.Invoke(null, new[] { rig });
                var crown = fRigCrown.GetValue(rig) as Array;
                if (crown != null) foreach (object lr in crown) mOffLine.Invoke(null, new[] { lr });
                var lamp = fRigLamp.GetValue(rig) as Light;
                if (lamp != null) lamp.intensity = 0f;
                var root = fRigRoot.GetValue(rig) as GameObject;
                if (root != null) root.SetActive(false);
                rigSetOwner(rig, null); rigSetAlpha(rig, 0f); rigSetAloftAlpha(rig, 0f); rigSetOn(rig, false); rigSetOffAt(rig, -1f);
                rigSetRadius(rig, -1f); rigSetHeights(rig, false); rigSetLive(rig, false);
                if (root != null && i >= 0 && i < rigPool.Length) rigPool[i].Push(rig);
            }
            catch (Exception e) { Fail("Aura-Optik (Release)", e); }
        }

        // 1.4.1: feste Eitr-Reserve fuer alle Gem-Auren aus der Tabelle (eigene und PoVs) und feste Aufschlaege der eigenen Supports.
        // PoV (GemBoard.ReserveOf): (Anteil x volles Eitr + 5 je Support-Verbindung [+ Gifts/Malice-Zuschlaege]) x CostMore
        // x max(0,1; 1 - Effizienz). Hier wird der Anteil durch den festen Wert ersetzt und der Aufschlag addiert, beides mit
        // denselben Faktoren; alles andere rechnet PoV wie bisher.
        // 2.3.6 (Entscheidung des Nutzers 07.12.2026, "PoVs neue Regel"): PoV 7.3.0 rechnet
        // ((Anteil x volles Eitr [+ Gifts]) x (1 + Anteil je Support x Supports) [+ Malice]) x CostMore x max(0,1; 1 - Effizienz).
        // Der feste Wert bekommt denselben Faktor: fester Wert x (1 + 0,2 x Supports). Der Regler (gem.board.support-reserve-inc)
        // und die Ausnahme fuer Gifts kommen aus PoVs eigener Methode. Unter PoV 7.2.1 gibt es sie nicht, dort bleibt es bei +5 je Support.
        internal static bool ReserveNewRule { get { return mReserveInc != null; } }

        // Rein (offline getestet): was zum Ergebnis von PoV dazukommt, vor CostMore und Effizienz.
        internal static float ReserveAdd(float fixedVal, float share, float fullEitr, float inc)
        {
            return (fixedVal - share * Math.Max(0f, fullEitr)) * (1f + Math.Max(0f, inc));
        }

        // Je Ausloesung eine Zeile fuer den Spieltest (einmal je Aura, Zahl der Supports und Ergebnis, hoechstens 60 je Sitzung)
        static readonly HashSet<string> reserveDiagSeen = new HashSet<string>();

        static void ReserveDiag(object def, int supports, float fixedVal, float inc, float costMore, float efficiency, float pov, float res)
        {
            if (reserveDiagSeen.Count >= 60) return;
            string id = defId(def);
            if (!reserveDiagSeen.Add(id + "|" + supports + "|" + Mathf.RoundToInt(res * 10f))) return;
            log.LogInfo("[Gem-Diag] Reserve " + id + ": fest " + Num(fixedVal) + ", Supports " + supports + ", Anteil +" + Num(inc * 100f) + " %, CostMore " +
                        Num(costMore) + ", Effizienz " + Num(efficiency) + ", PoV " + Num(pov) + " -> " + Num(res) +
                        " (Regel " + (ReserveNewRule ? "ab 7.3: fest x (1 + Anteil)" : "bis 7.2: fest + 5 je Support") + ")");
        }

        // PoVs Anteil fuer alle Supports einer Aura zusammen (0,2 x Zahl der Supports; Gifts: 0). 0 unter PoV 7.2.1.
        static float ReserveInc(object node)
        {
            if (mReserveInc == null || node == null) return 0f;
            try { return Math.Max(0f, (float)mReserveInc.Invoke(null, new object[] { node })); }
            catch (Exception e) { Fail("Reserve-Anteil", e); return 0f; }
        }

        static void ReservePostfix(object a, float efficiency, float fullEitr, ref float __result)
        {
            if (a == null) return;
            try
            {
                object gi = nodeGem(a);
                object def = gi != null ? giDef(gi) : null;
                if (def == null) return;
                float add = 0f, fixedVal = -1f, inc = 0f;
                bool any = false;
                ConfigEntry<float> fixedEitr;
                if (reserveById.TryGetValue(defId(def), out fixedEitr))
                {
                    float share = Convert.ToSingle(mDefP.Invoke(def, new object[] { "reserve-share" }));
                    fixedVal = Mathf.Max(0f, fixedEitr.Value);
                    inc = ReserveInc(a); // 2.3.6: unter PoV 7.3.0 mal (1 + Anteil je Support)
                    add += ReserveAdd(fixedVal, share, fullEitr, inc);
                    any = true;
                }
                IList links = fNodeSupports != null ? fNodeSupports.GetValue(a) as IList : null;
                if (links != null && supportByDef.Count > 0)
                    foreach (object link in links)
                    {
                        object sg = link != null ? nodeGem(link) : null;
                        object sd = sg != null ? giDef(sg) : null;
                        SupportSpec s;
                        if (sd == null || !supportByDef.TryGetValue(sd, out s) || s.Drawback != "upkeep") continue;
                        add += SupportValue(sd, s.Drawback, EffRank(sg));
                        any = true;
                    }
                float cut = QuietCut(a); // 1.6.0: Quiet Mind
                if (!any && !(cut > 0f)) return;
                float res = __result, costMore = 1f;
                if (any)
                {
                    object mods = fNodeMods.GetValue(a);
                    costMore = CostMoreSafe(mods != null ? (float)fCostMore.GetValue(mods) : 1f); // 2.4.2: nie negativ
                    res = Mathf.Max(0f, res + add * costMore * Mathf.Max(0.1f, 1f - efficiency));
                }
                if (cut > 0f)
                {
                    // nie unter die Haelfte des festen Werts, aber auch nie hoeher als ohne Quiet Mind
                    float floor = Mathf.Min(res, QuietFloor * (fixedVal >= 0f ? fixedVal : res));
                    res = Mathf.Max(res * (1f - cut), floor);
                }
                if (fixedVal >= 0f) ReserveDiag(def, links != null ? links.Count : 0, fixedVal, inc, costMore, efficiency, __result, res);
                __result = res;
            }
            catch (Exception e) { Fail("Reserve", e); }
        }

        // 1.4.1: Tooltip-Zeile "Eitr reserve" zeigt den festen Wert statt "25%" (PoV liest dort reserve-share).
        static void PropertiesPostfix(ItemDrop.ItemData item, ref IEnumerable<KeyValuePair<string, string>> __result)
        {
            if (item == null || __result == null) return;
            try
            {
                object def = mDefOf.Invoke(null, new object[] { item });
                if (def == null) return;
                ConfigEntry<float> fixedEitr;
                if (reserveById.Count > 0 && reserveById.TryGetValue(defId(def), out fixedEitr))
                {
                    string key = (string)mLocId.Invoke(null, new object[] { "gem.prop.reserve", "Eitr reserve" });
                    __result = ReserveRows(__result, key, Num(Mathf.Max(0f, fixedEitr.Value)));
                }
                // 2.0.6: Spell-Gems mit Waffen-Arten: "Takes from the weapon: blunt, fire; rest as fire"
                string note = SpellRestNote(def);
                if (note != null)
                    __result = TakesRows(__result, (string)mLocId.Invoke(null, new object[] { "gem.prop.takes", "Takes from the weapon" }), note);
            }
            catch (Exception e) { Fail("Reserve-Tooltip", e); }
        }

        static IEnumerable<KeyValuePair<string, string>> ReserveRows(IEnumerable<KeyValuePair<string, string>> rows, string key, string value)
        {
            foreach (KeyValuePair<string, string> row in rows)
                yield return row.Key == key ? new KeyValuePair<string, string>(key, value) : row;
        }

        // Eigene Icons fuer Kapazitaets-Gem und Auren (sonst nimmt PoV den Rohstein und warnt "Gem icon missing").
        static bool ArtPrefix(string key, ref Sprite __result)
        {
            string res;
            if (key == null || !iconKeys.TryGetValue(key, out res)) return true;
            Sprite s = LoadIcon(res);
            if (s == null) return true;
            __result = s;
            return false;
        }

        static Sprite LoadIcon(string res)
        {
            Sprite s;
            if (iconCache.TryGetValue(res, out s)) return s;
            iconCache[res] = null;
            try
            {
                using (System.IO.Stream st = typeof(PoVGemLevelsPlugin).Assembly.GetManifestResourceStream("icons." + res))
                {
                    if (st == null) { WarnOnce("icon-" + res, "Icon fehlt im Plugin: " + res); return null; }
                    var bytes = new byte[st.Length];
                    int read = 0;
                    while (read < bytes.Length) { int n = st.Read(bytes, read, bytes.Length - read); if (n <= 0) break; read += n; }
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    // byte[]-Fassung per Reflection: die Span-Ueberladung kann csc 5 nicht aufloesen
                    MethodInfo load = typeof(ImageConversion).GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
                    if (load == null || !(bool)load.Invoke(null, new object[] { tex, bytes, false }))
                    { WarnOnce("icon-" + res, "Icon nicht lesbar: " + res); return null; }
                    tex.name = "senf_" + res;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    s.name = tex.name;
                    iconCache[res] = s;
                    return s;
                }
            }
            catch (Exception e) { Fail("Icon", e); return null; }
        }

        // ---------------------------------------------------------------- Teil 2: Werte und Kosten

        static void PatchRankReaders(Harmony harmony, List<string> failed)
        {
            string[] types = { "PassiveTree.Gems.Curses", "PassiveTree.Gems.GemAuras", "PassiveTree.Gems.GemBoard",
                               "PassiveTree.Gems.GemCast", "PassiveTree.Gems.GemRuntime", "PassiveTree.Gems.GemSummons" };
            HarmonyMethod tr = Hm("RankTranspiler");
            foreach (string tn in types)
            {
                Type t = AccessTools.TypeByName(tn);
                if (t == null) { failed.Add(tn); continue; }
                foreach (MethodInfo m in AccessTools.GetDeclaredMethods(t))
                {
                    if (m.IsAbstract || m.IsGenericMethodDefinition || m.GetMethodBody() == null) continue;
                    bool reads = false;
                    try
                    {
                        foreach (KeyValuePair<OpCode, object> op in PatchProcessor.ReadMethodBody(m))
                            if (op.Key == OpCodes.Ldfld && IsRankField(op.Value as FieldInfo)) { reads = true; break; }
                    }
                    catch (Exception) { reads = false; }
                    if (!reads) continue;
                    MethodInfo target = m;
                    int before = rankSites;
                    Try(failed, t.Name + "." + m.Name, delegate { harmony.Patch(target, null, null, tr); });
                    if (rankSites > before) rankMethods++;
                }
            }
            if (rankMethods == 0) failed.Add("keine Rang-Stellen gefunden");
        }

        static bool IsRankField(FieldInfo f)
        {
            return f != null && f.Name == "Rank" && f.DeclaringType == tGemInstance;
        }

        static IEnumerable<CodeInstruction> RankTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo eff = AccessTools.Method(typeof(PoVGemLevelsPlugin), "EffRank");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.opcode == OpCodes.Ldfld && IsRankField(ci.operand as FieldInfo))
                {
                    ci.opcode = OpCodes.Call;
                    ci.operand = eff;
                    rankSites++;
                }
                yield return ci;
            }
        }

        static IEnumerable<CodeInstruction> ResolveTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo set = AccessTools.Method(typeof(PoVGemLevelsPlugin), "SetCap");
            foreach (CodeInstruction ci in instructions)
            {
                var f = ci.operand as FieldInfo;
                if (ci.opcode == OpCodes.Stfld && f != null && f.Name == "Capacity" && f.DeclaringType == tNode)
                {
                    ci.opcode = OpCodes.Call;
                    ci.operand = set;
                    capSites++;
                }
                yield return ci;
            }
        }

        static IEnumerable<CodeInstruction> RowsTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo eff = AccessTools.Method(typeof(PoVGemLevelsPlugin), "EffRankOfItem");
            foreach (CodeInstruction ci in instructions)
            {
                var m = ci.operand as MethodInfo;
                if (ci.opcode == OpCodes.Call && m != null && m.Name == "RankOf" && m.DeclaringType == mItemOf.DeclaringType)
                {
                    ci.operand = eff;
                    rowSites++;
                }
                yield return ci;
            }
        }

        // Ersetzt "ldfld GemInstance::Rank" in den Wert-Methoden: Rang 5 -> Gem-Level (5..Max).
        // 2.0.0: nur fuer Gems mit Hoechstrang 5; PoVs Skill-Gems (Rang bis 15) behalten ihren Rang.
        // 2.0.5 (Entscheidung des Nutzers 04.12.2026, "wie PoV-Skills"): XP-Level bis gemMax (15), dazu PoVs "+Gem-Level" aus dem
        // Baum wie bei PoVs Skill-Gems. Der Baum-Bonus gilt auch unter Rang 5, wie bei PoV.
        // 2.4.0: ohne Deckel (bis 2.3.6 hoechstens 5 ueber dem XP-Hoechstlevel), siehe WorkingLevel.
        public static int EffRank(object gi)
        {
            int r = giRank(gi);
            if (!gemOn) return r;
            try
            {
                object d = giDef(gi);
                if (!OwnLevels(d)) return r;
                // 2.3.6: Ein Rang ueber 5 an einem Gem mit Hoechstrang 5 kommt nur aus EffRankOfItem (Tooltip: PoV baut dort eine
                // GemInstance ohne Iid aus dem Rang des Items) und ist schon das wirksame Level. Vorher fiel er hier auf 5 zurueck,
                // und Titel und Beschreibung im Tooltip standen auf Level 5 (plus Baum).
                if (r > MaxRank) return r;
                int xl = r;
                if (r >= MaxRank) { EnsureLoaded(); xl = LevelOf(gi); }
                return WorkingLevel(xl, TreeBonus(d), MaxFor(gi));
            }
            catch (Exception e) { Fail("Rang", e); return r; }
        }

        // 2.0.5: Rang bzw. XP-Level ohne Baum-Bonus (Kapazitaetskosten: Baum-Level kosten nichts, wie bei PoV)
        static int XpRank(object gi)
        {
            int r = giRank(gi);
            if (r < MaxRank || !gemOn || !OwnLevels(giDef(gi))) return r;
            EnsureLoaded();
            return LevelOf(gi);
        }

        // Rein (offline getestet): wirksames Level aus XP-Level (bzw. Rang) und Bonus aus Baum und Ausruestung.
        // 2.4.0 (Entscheidung des Nutzers 07.12.2026, "Wie PoV aufheben"): kein Deckel mehr. Bis 2.3.6 war bei XP-Hoechstlevel + 5
        // Schluss (15 + 5 = 20, mit Tempered Facet 25). PoV 7.4.0 rechnet GemLevels.Working = Clamp(Rang, 1, Hoechstrang) + Bonus
        // ohne Obergrenze; genauso hier: das XP-Level bleibt beim XP-Hoechstlevel, der Bonus kommt ungedeckelt dazu.
        // Die Balance oberhalb von Level 20 ist nicht getestet.
        internal static int WorkingLevel(int xpLevel, int treeBonus, int xpMax)
        {
            return Mathf.Clamp(xpLevel, 1, Math.Max(MaxRank, xpMax)) + Math.Max(0, treeBonus);
        }

        // Rein (offline getestet): PoVs GemLevels.Bonus = Max(0, Floor(Stat GemLevel + 0,001))
        internal static int TreeLevel(float stat) { return Math.Max(0, Mathf.FloorToInt(stat + 0.001f)); }

        // "+Gem-Level" aus dem Baum fuer einen Gem mit Hoechstrang 5: PoVs Stat GemLevel ueber GemLevels.ChipsOf(def) wie in
        // GemLevels.Bonus (das fuer diese Gems 0 liefert, weil PoV nur Skill-Gems so steigen laesst). Je Def 1 s zwischengespeichert.
        static MethodInfo mChipsOf, mStatGetChips;
        static object statGemLevel;
        static readonly Dictionary<object, int> treeByDef = new Dictionary<object, int>();
        static float treeAt = -10f;

        static int TreeBonus(object def)
        {
            if (def == null || mChipsOf == null || mStatGetChips == null || statGemLevel == null || mProgressCur == null || fProgressStats == null)
                return 0;
            float now = Time.time;
            if (now - treeAt > 1f || now < treeAt) { treeByDef.Clear(); treeAt = now; }
            int b;
            if (treeByDef.TryGetValue(def, out b)) return b;
            b = 0;
            try
            {
                object prog = mProgressCur.Invoke(null, null);
                object stats = prog != null ? fProgressStats.GetValue(prog) : null;
                if (stats != null)
                    b = TreeLevel(Convert.ToSingle(mStatGetChips.Invoke(stats, new[] { statGemLevel, mChipsOf.Invoke(null, new[] { def }) })));
            }
            catch (Exception) { b = 0; }
            treeByDef[def] = b;
            return b;
        }

        // 2.0.0: Gem-Level gibt es nur fuer Gems mit Hoechstrang 5 (PoV 7: Trigger, Supports, Auren, Kapazitaets-Gem). Effekte,
        // Zauber, Techniken und verliehene Gems haben in PoV 7 eigene Raenge bis 15 (GemDef.TopRank) und bleiben ganz bei PoV.
        static readonly Dictionary<object, bool> levelsByDef = new Dictionary<object, bool>();

        static bool OwnLevels(object def)
        {
            if (def == null) return false;
            bool r;
            if (levelsByDef.TryGetValue(def, out r)) return r;
            try { r = (int)mDefTopRank.Invoke(def, null) == MaxRank; }
            catch (Exception) { r = false; }
            levelsByDef[def] = r;
            return r;
        }

        static object ItemDef(ItemDrop.ItemData it)
        {
            if (it == null || it.m_dropPrefab == null) return null;
            try { return mCatOfPrefab.Invoke(null, new object[] { it.m_dropPrefab.name }); }
            catch (Exception) { return null; }
        }

        // 2.0.0: PoV 7 liest den Rang ueber Node.Rank -> GemLevels.Working(g, stats) = Clamp(Rang + Bonus, 1, Hoechstrang);
        // PoV 7.4.0: Clamp(Rang, 1, Hoechstrang) + Bonus, ohne Obergrenze.
        // Fuer Gems mit Hoechstrang 5 auf Rang 5 kommt hier das Gem-Level dazu (vorher: Transpiler an jeder Lesestelle).
        static void WorkingPostfix(object __0, ref int __result)
        {
            if (!gemOn || __0 == null) return; // 2.0.5: auch unter Rang 5 (Baum-Bonus)
            try
            {
                int l = EffRank(__0);
                if (l > __result) __result = l;
            }
            catch (Exception e) { Fail("Rang", e); }
        }

        // Ersetzt "stfld Node::Capacity" in GemBoard.Resolve.
        public static void SetCap(object node, float v)
        {
            try
            {
                object gi = nodeGem(node);
                if (gi != null)
                {
                    if (gemOn && gemCost > 0f)
                    {
                        int l = XpRank(gi); // 2.0.5: ohne Baum-Bonus
                        if (l > MaxRank) v *= 1f + gemCost * (l - MaxRank);
                    }
                }
            }
            catch (Exception e) { Fail("Kosten", e); }
            setNodeCapacity(node, v);
        }

        // GemCatalog.Rank(v, rank) = v * (1 + 0,1 * Clamp(rank-1, 0, 4)); fuer rank > 5 weiter steigend.
        static bool RankPrefix(float v, int rank, ref float __result)
        {
            if (rank <= MaxRank) return true;
            __result = RankValue(v, rank, gemStrength);
            return false;
        }

        // Rein (offline getestet): Wert eines Gems mit Hoechstrang 5 auf einem Level ueber 5.
        internal static float RankValue(float v, int rank, float strength)
        {
            return v * (1f + PovRankStep * (MaxRank - 1) + strength * (rank - MaxRank));
        }

        // ---------------------------------------------------------------- 2.4.2: Klemmen gegen das Kippen ueber Level 20
        // Seit 2.4.0 hat das wirksame Level keinen Deckel mehr. Fast alle Werte wachsen dann nur weiter; EINER kippt: PoV rechnet
        // beim Support "economy" (Thrifty Facet) CostMore = 1 - Wert("cheaper") (GemBoard.SupportOn), Grundwert 25 %. Mit dem
        // Level-Faktor sind das 72,5 % bei Level 20, 97,5 % bei Level 30, 100 % bei Level 31 (Kosten und Reserve 0) und ab Level
        // 32 mehr als 100 % (negatives CostMore; zwei solche Supports ergaeben wieder ein positives Vorzeichen). PoV selbst
        // begrenzt nur das Endergebnis der Zauberkosten auf mindestens 0 (SpellGems.Cost: Max(0, ...)), CostMore nicht.
        // Entscheidung des Managers 08.12.2026 (Routine, keine Balance-Aenderung im geprueften Bereich): bis einschliesslich
        // Level 30 aendert sich nichts, darueber gilt der Wert von Level 30. Mit der Voreinstellung (10 % je Level) sind das
        // genau 97,5 %; die Klemme ist dieser feste Wert, damit sie auch bei einer anderen "Strength per level" nie kippt.
        // Alle uebrigen Stellen der Form "1 - Wert" in PoVs SupportOn (less, shorter) sind Nachteile und laufen ueber Soften
        // (dort geklemmt); "cost", "after" und "catch" skaliert PoV 7.4.0 gar nicht mit dem Rang (GemCatalog.rankFree).
        internal const float CostCutMax = 0.975f;
        internal const string CostCutParam = "cheaper";
        internal static bool costCutClampOn;   // Patch an GemCatalog.Value sitzt (Autopilot, Startzeile)

        // Rein (offline getestet): Kostensenkung eines Supports, nie 100 % und nie mehr.
        internal static float CostCutClamp(float v) { return v > CostCutMax ? CostCutMax : v; }

        // Rein (offline getestet): Kosten-Faktor fuer GEs eigene Rechnungen (Reserve, Gem-Karte): nie negativ, NaN zaehlt als 1.
        // Mit der Klemme oben bleibt PoVs CostMore ohnehin ueber 0; das hier schuetzt vor einem Wert aus anderer Quelle.
        internal static float CostMoreSafe(float costMore)
        {
            if (float.IsNaN(costMore)) return 1f;
            return costMore < 0f ? 0f : costMore;
        }

        // Postfix an GemCatalog.Value(def, name, rank), Priority.Last
        static void ValueClampPostfix(string __1, ref float __result)
        {
            if (__1 == CostCutParam) __result = CostCutClamp(__result);
        }

        // Ersetzt GemItems.RankOf(item) in GemText.Rows, damit der Tooltip die Level-Werte zeigt.
        public static int EffRankOfItem(ItemDrop.ItemData it)
        {
            int r = it == null ? 1 : Mathf.Clamp(it.m_quality, 1, MaxRank);
            // 2.0.0: PoVs eigener Rang (Skill-Gems bis 15, rangfreie 1)
            if (it != null && mRankOfItem != null)
            {
                try { r = (int)mRankOfItem.Invoke(null, new object[] { it }); }
                catch (Exception) { }
            }
            if (!gemOn) return r;
            object def = ItemDef(it);
            if (!OwnLevels(def)) return r;
            try
            {
                string iid = ItemIid(it);
                int xl = r;
                if (r >= MaxRank && iid != null)
                {
                    float into, next;
                    xl = GemLevelFromXp(ItemXp(it, iid), MaxForIid(iid), out into, out next);
                    xl = Math.Min(xl, ItemGrant(it, iid, xl));
                }
                return WorkingLevel(xl, TreeBonus(def), MaxForIid(iid)); // 2.0.5: mit Baum-Bonus
            }
            catch (Exception e) { Fail("Tooltip", e); return r; }
        }

        // 1.5.0: Level-Stand eines Items: am Item (vom Board genommen), sonst aus den Spielerdaten, sonst das XP-Level (vor 1.5.0).
        static int ItemGrant(ItemDrop.ItemData it, string iid, int xpLevel)
        {
            string s;
            int g;
            if (it.m_customData != null && it.m_customData.TryGetValue(GrantKey, out s) && int.TryParse(s, NumberStyles.Integer, Inv, out g)) return g;
            if (Player.m_localPlayer == null) return xpLevel;
            EnsureLoaded();
            return grantByIid.TryGetValue(iid, out g) ? g : xpLevel;
        }

        static void RowsPostfix(ItemDrop.ItemData item, List<string> __result)
        {
            if (item == null || __result == null) return;
            try
            {
                AddNow(item, __result); // 2.0.10: wirkende Werte "(now X)" und Herkunft (PoVGemLevels.Now.cs)
                if (fireDef != null && firePrefabId != null && item.m_dropPrefab != null && item.m_dropPrefab.name == firePrefabId)
                    FireRows(item, __result); // 1.5.0: aktueller Schaden der Feuer-Aura
                AddSupportedBy(item, __result); // 2.0.7: Zeile mit allen passenden Supports, seit 2.0.11 "Compatible supports (n): ..."
                string level = LevelLine(item);
                if (level != null) __result.Add(level);
            }
            catch (Exception e) { Fail("Tooltip", e); }
        }

        // Goldene Zeile "Level l/max ... XP a/b" eines Gems mit eigenem Level (Rang 5, Hoechstrang 5), sonst null.
        // 2.3.6: aus RowsPostfix geloest, damit PoVs Gem-Karte (ab 7.3.0) dieselbe Zeile bekommt (PoVGemLevels.Card.cs).
        static string LevelLine(ItemDrop.ItemData item)
        {
            {
                if ((!gemOn || Mathf.Clamp(item.m_quality, 1, MaxRank) < MaxRank || !OwnLevels(ItemDef(item)))) return null; // 2.0.0
                string iid = ItemIid(item);
                float x = iid != null ? ItemXp(item, iid) : 0f;
                float into, next;
                int rank = Mathf.Clamp(item.m_quality, 1, MaxRank);
                int max = MaxForIid(iid); // 1.6.0: mit Tempered Facet hoeher
                int xl = GemLevelFromXp(x, max, out into, out next);
                int lvl = iid == null ? xl : Math.Min(xl, ItemGrant(item, iid, xl)); // 1.5.0: Level-Deckel
                int eff = WorkingLevel(lvl, TreeBonus(ItemDef(item)), max); // 2.0.5: plus "+Gem-Level" aus dem Baum
                var sb = new StringBuilder("<color=#E8C25A>Level ").Append(lvl).Append('/').Append(max);
                if (eff > lvl) sb.Append(" +").Append(eff - lvl).Append(" from tree");
                if (eff > MaxRank)
                    sb.Append(" · values +").Append(Num((PovRankStep * (MaxRank - 1) + gemStrength * (eff - MaxRank)) * 100f)).Append('%');
                if (lvl > MaxRank) sb.Append(" · cost x").Append(Num(1f + gemCost * (lvl - MaxRank)));
                if (xl > lvl) sb.Append(" · held: level ").Append(xl).Append(" needs free board capacity");
                if (TemperBonus > 0 && max == gemMax && iid != null)
                {
                    // 1.6.0: gespeicherte Level ueber dem Hoechstlevel wirken nur mit Tempered Facet
                    float i2, n2;
                    int kept = Math.Min(GemLevelFromXp(x, gemMax + TemperBonus, out i2, out n2), ItemGrant(item, iid, gemMax + TemperBonus));
                    if (kept > max) sb.Append(" · level ").Append(kept).Append(" with Tempered Facet");
                }
                if (xl < max) sb.Append(" · XP ").Append(Mathf.FloorToInt(into)).Append('/').Append(Mathf.CeilToInt(next));
                else if (xl == lvl) sb.Append(" · max level");
                return sb.Append("</color>").ToString();
            }
        }

        // ---------------------------------------------------------------- Erfahrung

        static void AwardPostfix(Character c)
        {
            if (c == null) return;
            try
            {
                ZDOID id = c.GetZDOID();
                var last = (ZDOID)fLastCredited.GetValue(null);
                if (!last.Equals(id) || id.Equals(lastProcessed)) return; // PoV hat diesen Kill nicht (oder schon) gutgeschrieben
                lastProcessed = id;
                Player p = Player.m_localPlayer;
                if (p == null) return;
                IDictionary cells = BoardCells();
                if (cells == null || cells.Count == 0) return;
                float amount = Convert.ToSingle(mKillXp.Invoke(null, new object[] { c }));
                if (!(amount > 0f) || float.IsInfinity(amount)) return;
                EnsureLoaded();

                List<string> ups = null;
                bool changed = false;
                foreach (object gi in new ArrayList(cells.Values))
                {
                    if (gi == null) continue;
                    if (!gemOn || giRank(gi) < MaxRank || !OwnLevels(giDef(gi))) continue; // 2.0.0: keine Skill-Gems
                    string iid = giIid(gi);
                    if (string.IsNullOrEmpty(iid)) continue;
                    int before = LevelOf(gi);
                    // 1.5.0: Gems sammeln bis zum XP-Hoechstlevel weiter, auch wenn ihr Level wegen voller Kapazitaet steht
                    int xpBefore = XpLevel(gi);
                    if (xpBefore >= MaxFor(gi)) continue;
                    float x;
                    xpByIid.TryGetValue(iid, out x);
                    xpByIid[iid] = x + amount;
                    levelCache.Remove(iid);
                    changed = true;
                    int xpAfter = XpLevel(gi);
                    if (xpAfter > xpBefore) TryRaise(gi); // nur so weit, wie die Kapazitaet traegt
                    int after = LevelOf(gi);
                    if (after > before)
                    {
                        if (ups == null) ups = new List<string>();
                        ups.Add(GemName(gi) + " reached level " + after);
                    }
                    if (xpAfter > xpBefore && after < xpAfter)
                    {
                        if (ups == null) ups = new List<string>();
                        ups.Add(GemName(gi) + ": level " + xpAfter + " is held, board capacity full (stays at " + after + ")");
                    }
                }
                if (changed) Save(p);
                if (ups != null)
                {
                    InvalidateBoard();
                    foreach (string u in ups)
                    {
                        log.LogInfo("Gem-Level: " + u);
                        if (cfgMessages.Value) p.Message(MessageHud.MessageType.TopLeft, u);
                    }
                }
            }
            catch (Exception e) { Fail("Erfahrung", e); }
        }

        static void ItemOfPostfix(object g, ItemDrop.ItemData __result)
        {
            if (g == null || __result == null || Player.m_localPlayer == null) return;
            try
            {
                if (giRank(g) < MaxRank || !OwnLevels(giDef(g))) return;
                string iid = giIid(g);
                if (string.IsNullOrEmpty(iid)) return;
                EnsureLoaded();
                float x;
                if (!xpByIid.TryGetValue(iid, out x) || !(x > 0f)) return;
                if (__result.m_customData == null) __result.m_customData = new Dictionary<string, string>();
                __result.m_customData[ItemXpKey] = x.ToString("R", Inv);
                int gr;
                if (grantByIid.TryGetValue(iid, out gr)) __result.m_customData[GrantKey] = gr.ToString(Inv); // 1.5.0: Stand reist mit
            }
            catch (Exception e) { Fail("Item", e); }
        }

        static void InstanceOfPostfix(ItemDrop.ItemData it, object __result)
        {
            if (it == null || __result == null || it.m_customData == null || Player.m_localPlayer == null) return;
            try
            {
                string s;
                float x;
                if (!it.m_customData.TryGetValue(ItemXpKey, out s) || !float.TryParse(s, NumberStyles.Float, Inv, out x) || !(x >= 0f)) return;
                string iid = giIid(__result);
                if (string.IsNullOrEmpty(iid)) return;
                EnsureLoaded();
                // 1.5.0: Level-Stand vom Item uebernehmen (fehlt er, ist es ein Item aus der Zeit vor 1.5.0)
                string gs;
                int g, curG;
                bool grantChanged = it.m_customData.TryGetValue(GrantKey, out gs) && int.TryParse(gs, NumberStyles.Integer, Inv, out g) &&
                                    g >= MaxRank && (!grantByIid.TryGetValue(iid, out curG) || curG != g);
                if (grantChanged) SetGrant(iid, int.Parse(gs, NumberStyles.Integer, Inv));
                float cur;
                if (!grantChanged && xpByIid.TryGetValue(iid, out cur) && Math.Abs(cur - x) < 0.001f) return;
                xpByIid[iid] = x; // das Item traegt den Stand, mit dem es vom Board kam
                levelCache.Remove(iid);
                Save(Player.m_localPlayer);
            }
            catch (Exception e) { Fail("Item", e); }
        }

        // ---------------------------------------------------------------- Level und Speicher

        static int LevelOf(object gi)
        {
            int r = giRank(gi);
            if (r < MaxRank || !gemOn || !OwnLevels(giDef(gi))) return r; // 2.0.0: Skill-Gems: PoVs Rang
            string iid = giIid(gi);
            if (string.IsNullOrEmpty(iid)) return MaxRank;
            int lvl;
            float x, into, next;
            if (levelCache.TryGetValue(iid, out lvl)) return lvl;
            xpByIid.TryGetValue(iid, out x);
            lvl = GemLevelFromXp(x, MaxForIid(iid), out into, out next); // 1.6.0: Tempered Facet hebt das Hoechstlevel
            lvl = Math.Min(lvl, GrantOf(iid, lvl)); // 1.5.0: Level-Deckel durch die Kapazitaet
            levelCache[iid] = lvl;
            return lvl;
        }

        // 1.5.0: Level allein aus den gesammelten XP (ohne Deckel), fuer Gems auf Rang 5 mit eingeschaltetem Gem-Level.
        static int XpLevel(object gi)
        {
            string iid = giIid(gi);
            if (string.IsNullOrEmpty(iid)) return MaxRank;
            float x, into, next;
            xpByIid.TryGetValue(iid, out x);
            return GemLevelFromXp(x, MaxForIid(iid), out into, out next);
        }

        // Stand eines Gems; ohne Eintrag (Gem aus der Zeit vor 1.5.0) behaelt er sein XP-Level, ab dann gilt der Deckel.
        static int GrantOf(string iid, int xpLevel)
        {
            int g;
            if (grantByIid.TryGetValue(iid, out g)) return g;
            grantByIid[iid] = xpLevel;
            return xpLevel;
        }

        static void SetGrant(string iid, int g)
        {
            grantByIid[iid] = Math.Max(MaxRank, g);
            levelCache.Remove(iid);
        }

        // Hebt den Stand Stufe fuer Stufe bis zum XP-Level an, solange PoVs Board-Rechnung danach nicht ueber der Kapazitaet liegt.
        // Gibt die Zahl der gewonnenen Stufen zurueck. Ohne PoVs ResolveNow (capCheckOff) gilt wie bis 1.4.2: kein Deckel.
        static int TryRaise(object gi)
        {
            string iid = giIid(gi);
            if (string.IsNullOrEmpty(iid)) return 0;
            int xl = XpLevel(gi);
            int g = GrantOf(iid, xl), start = g;
            while (g < xl)
            {
                SetGrant(iid, g + 1);
                if (capCheckOff || BoardFits()) { g++; continue; }
                SetGrant(iid, g);
                break;
            }
            return g - start;
        }

        // PoVs eigene Rechnung fuer das aktuelle Board (GemPlayer.ResolveNow, wie in GemPlayer.Validate): passt es in die Kapazitaet?
        static bool BoardFits()
        {
            inTrial = true; // ResolvePostfix ignoriert diese Probe-Rechnungen
            try
            {
                object state = fPlayerState.GetValue(null);
                if (state == null) return false;
                object scheme = mResolveNow.Invoke(null, new[] { state });
                return scheme != null && !(bool)mCapOver.Invoke(scheme, null);
            }
            catch (Exception e) { Fail("Kapazitaetspruefung", e); return false; }
            finally { inTrial = false; }
        }

        // Nach einer Board-Neuberechnung (Gem herausgenommen, Azure Expanse gestiegen ...): angehaltene Gems weiter anheben.
        // Laeuft im Hauptthread aus Update(), hoechstens alle 2 s.
        static void ProcessRaises()
        {
            raiseCheck = false;
            raiseAt = Time.realtimeSinceStartup + 2f;
            Player p = Player.m_localPlayer;
            if (p == null || !gemOn || capCheckOff) return;
            try
            {
                IDictionary cells = BoardCells();
                if (cells == null || cells.Count == 0) return;
                EnsureLoaded();
                List<string> ups = null;
                foreach (object gi in new ArrayList(cells.Values))
                {
                    if (gi == null || giRank(gi) < MaxRank || !OwnLevels(giDef(gi))) continue;
                    string iid = giIid(gi);
                    if (string.IsNullOrEmpty(iid)) continue;
                    int xl = XpLevel(gi);
                    if (GrantOf(iid, xl) >= xl) continue;
                    if (TryRaise(gi) <= 0) continue;
                    if (ups == null) ups = new List<string>();
                    ups.Add(GemName(gi) + " reached level " + LevelOf(gi) + " (capacity freed)");
                }
                if (ups == null) return;
                Save(p);
                InvalidateBoard();
                foreach (string u in ups)
                {
                    log.LogInfo("Gem-Level: " + u);
                    if (cfgMessages.Value) p.Message(MessageHud.MessageType.TopLeft, u);
                }
            }
            catch (Exception e) { Fail("Level-Deckel", e); }
        }

        static int GemLevelFromXp(float xp, out float into, out float next) { return GemLevelFromXp(xp, gemMax, out into, out next); }

        // 1.6.0: Hoechstlevel je Gem (Tempered Facet: gemMax + Bonus); die Tabelle reicht bis zum groessten moeglichen Level.
        static int GemLevelFromXp(float xp, int max, out float into, out float next)
        {
            int top = Math.Max(max, gemMax + TemperBonus);
            if (needGem == null || needGem.Length <= top) needGem = Table(cfgGemXp.Value, top);
            return LevelFromXp(xp, MaxRank, Math.Max(MaxRank, max), needGem, out into, out next);
        }

        static int LevelFromXp(float xp, int start, int max, float[] need, out float into, out float next)
        {
            int l = start;
            float rest = xp > 0f ? xp : 0f;
            while (l < max && rest >= need[l]) { rest -= need[l]; l++; }
            into = rest;
            next = l < max ? need[l] : 0f;
            return l;
        }

        // need[L] = Erfahrung von Level L auf L+1 = Faktor x PoV-Charakterkurve (Plugin.XpForLevel).
        static float[] Table(float factor, int max)
        {
            var t = new float[max + 1];
            for (int l = 1; l <= max; l++)
            {
                float baseXp = 0f;
                try { if (mXpForLevel != null) baseXp = Convert.ToSingle(mXpForLevel.Invoke(null, new object[] { l })); }
                catch (Exception) { baseXp = 0f; }
                if (!(baseXp > 0f)) baseXp = Mathf.Round(20.7f * Mathf.Pow(l, 1.1f));
                t[l] = Math.Max(1f, factor * baseXp);
            }
            return t;
        }

        static void EnsureLoaded()
        {
            Player p = Player.m_localPlayer;
            string raw = null;
            if ((object)p != null && p.m_customData != null) p.m_customData.TryGetValue(SaveKey, out raw);
            if (ReferenceEquals(p, loadedFor) && ReferenceEquals(raw, lastRaw)) return;
            // Anderer Spieler oder Profil neu geladen: Stand aus dem Profil uebernehmen.
            xpByIid.Clear();
            levelCache.Clear();
            grantByIid.Clear();
            loadedFor = p;
            lastRaw = raw;
            string grants = null;
            if ((object)p != null && p.m_customData != null) p.m_customData.TryGetValue(GrantKey, out grants);
            if (!string.IsNullOrEmpty(grants))
                foreach (string part in grants.Split(';'))
                {
                    int eq = part.IndexOf('=');
                    int g;
                    if (eq > 0 && int.TryParse(part.Substring(eq + 1), NumberStyles.Integer, Inv, out g) && g >= MaxRank)
                        grantByIid[part.Substring(0, eq)] = g;
                }
            if (string.IsNullOrEmpty(raw)) return;
            foreach (string part in raw.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                float x;
                if (float.TryParse(part.Substring(eq + 1), NumberStyles.Float, Inv, out x) && x >= 0f && !float.IsInfinity(x))
                    xpByIid[part.Substring(0, eq)] = x;
            }
        }

        static void Save(Player p)
        {
            if (p == null || p.m_customData == null) return;
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, float> kv in xpByIid)
            {
                if (kv.Key.IndexOf('=') >= 0 || kv.Key.IndexOf(';') >= 0) continue;
                sb.Append(kv.Key).Append('=').Append(kv.Value.ToString("R", Inv)).Append(';');
            }
            string s = sb.ToString();
            // 1.5.0: Level-Staende (nur fuer Gems mit gesammelten XP, sonst waechst die Liste mit jedem je gesehenen Gem)
            var gb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in grantByIid)
            {
                if (kv.Key.IndexOf('=') >= 0 || kv.Key.IndexOf(';') >= 0 || !xpByIid.ContainsKey(kv.Key)) continue;
                gb.Append(kv.Key).Append('=').Append(kv.Value.ToString(Inv)).Append(';');
            }
            p.m_customData[GrantKey] = gb.ToString();
            p.m_customData[SaveKey] = s;
            lastRaw = s;
            loadedFor = p;
        }

        static void InvalidateBoard()
        {
            try
            {
                if (mInvalidate != null) mInvalidate.Invoke(null, null);
                if (mSchemeChanged != null) mSchemeChanged.Invoke(null, null);
            }
            catch (Exception e) { Fail("Neuberechnung", e); }
        }

        // ---------------------------------------------------------------- Hilfen

        static IDictionary BoardCells()
        {
            object state = fPlayerState.GetValue(null);
            return state != null ? fBoardCells.GetValue(state) as IDictionary : null;
        }

        // Geschliffener Gem (kein Rohstein, kein Meissel): PoV kennt zum Prefab eine GemDef.
        static bool IsCutGem(ItemDrop.ItemData it)
        {
            return it != null && it.m_dropPrefab != null && mCatOfPrefab.Invoke(null, new object[] { it.m_dropPrefab.name }) != null;
        }

        static string ItemIid(ItemDrop.ItemData it)
        {
            string iid;
            return it.m_customData != null && it.m_customData.TryGetValue(IidKey, out iid) && !string.IsNullOrEmpty(iid) ? iid : null;
        }

        static float ItemXp(ItemDrop.ItemData it, string iid)
        {
            string s;
            float x;
            if (it.m_customData != null && it.m_customData.TryGetValue(ItemXpKey, out s) && float.TryParse(s, NumberStyles.Float, Inv, out x)) return x;
            if (Player.m_localPlayer == null) return 0f;
            EnsureLoaded();
            return xpByIid.TryGetValue(iid, out x) ? x : 0f;
        }

        static string GemName(object gi)
        {
            try { return (string)mCatName.Invoke(null, new[] { giDef(gi) }); }
            catch (Exception) { return "Gem"; }
        }

        static string Num(float v) { return v.ToString(Mathf.Approximately(v, Mathf.Round(v)) ? "0" : "0.##", Inv); }

        static void WarnOnce(string key, string msg) { if (warned.Add(key)) log.LogWarning(msg); }

        static void Fail(string area, Exception e)
        {
            Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
            WarnOnce("fail-" + area, "Fehler (" + area + "): " + inner.GetType().Name + ": " + inner.Message);
        }
    }

}
