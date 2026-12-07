// PoV Gem Extensions 1.6.0, Stufe 3 (Auftrag des Hauptchats 03.12.2026): elf neue Trigger (Uncut Trigger Gem).
// 2.0.0 (PoV 7.0.1): Trigger laufen ueber PoVs Energie (MetaEnergy): jedes Ereignis gibt "gain" Energie (steigt mit Rang und
// Level, Surging Current +40 %), bei "energy" (100) loest der Trigger den naechsten Zauber daneben aus, reihum; Spare Spark
// behaelt die Energie mit 20 %. Eigene Ereignisse ueber TriggerEvent.Custom (GemDef.CustomEvent = Gem-Id), wie die Mod-API
// sie mit Valheiman.Api.Gems.Fire ausloest; wir bauen das GemEvent selbst, weil Kill-Ereignisse Boss und Leichen-Leben
// brauchen. PoV zaehlt je Schlag einmal (GemEvent.Action). On Spell Cast ist gedeckelt (nur Handzauber, nicht waehrend PoV
// einen Trigger abarbeitet, hoechstens alle 0,3 s, Ruhezeit 1,5 s), damit keine Kette Zauber -> Trigger -> Zauber entsteht.
// Ausgeloest wird wie bei PoV beim Spieler, dem die Gems gehoeren:
// - direkt beim eigenen Spieler: When Struck, On Dodge, Last Stand (Character.ApplyDamage/RPC_Damage), On Spell Cast
//   (Humanoid.StartAttack), Battle Rhythm (Update, solange Kampf ist);
// - beim Besitzer des Gegners und per RPC "senfdeckel_GemEvent" zum Angreifer (wie PoVs PT_GemKill): On Kill und die drei
//   Kill-Trigger nach Zustand (Character.OnDeath), On Stagger (Character.AddStaggerDamage), On Sneak Attack (Valheims
//   Schleichangriff in Character.RPC_Damage, erkannt an m_backstabTime).
// Gem-Treffer (Skill None, Echo) loesen wie bei PoVs Kill-Triggern nichts aus, damit keine Ketten entstehen.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        sealed class TriggerSpec
        {
            public readonly string Id, Name, Glyph, Text, Flavor;
            public readonly int Event, Provides;
            public readonly long Tags;
            public readonly float Gain, Cooldown;
            public bool RankRest; // Ruhezeit wird mit Rang und Level kuerzer (Last Stand 30 -> 21 s)
            public TriggerSpec(string id, string name, int ev, int provides, long tags, float gain, float cooldown,
                               string glyph, string text, string flavor)
            {
                Id = id; Name = name; Event = ev; Provides = provides; Tags = tags; Gain = gain; Cooldown = cooldown;
                Glyph = glyph; Text = text; Flavor = flavor;
            }
            // 2.3.0 Stufe D (Runestone): weitere Werte eines Triggers fuer Text und Wirkung, wie CurseSpec.X
            public readonly List<string> Extras = new List<string>();
            public readonly List<float> ExtraValues = new List<float>();
            public readonly List<bool> ExtraPcts = new List<bool>();
            public TriggerSpec X(string param, float value, bool pct) { Extras.Add(param); ExtraValues.Add(value); ExtraPcts.Add(pct); return this; }
        }

        // Interne Ereignis-Codes (RPC zwischen Besitzer des Gegners und Angreifer); bei PoV laufen sie als Custom-Ereignis mit
        // der Gem-Id als Namen.
        const int EvKill = 101, EvStruck = 102, EvDodge = 103, EvLastStand = 104, EvStagger = 105, EvKillPoison = 106, EvKillChill = 107,
                  EvKillShock = 108, EvCast = 109, EvSneak = 110, EvRhythm = 111, EvDestiny = 112; // EvDestiny: 2.2.0
        const int EvCustom = 7;          // PoV 7: TriggerEvent.Custom
        const float RhythmStep = 0.6f;   // Battle Rhythm: Energie je Takt im Kampf
        const float CastGap = 0.3f;      // On Spell Cast: hoechstens ein Zauber je 0,3 s zaehlt
        const string EnergyLink = "<link=\"meta-energy\">energy</link>";
        // Ctx: Target 1, Position 2, Weapon 4, Incoming 16, Death 32, Crit 128. Tags: Attack 1048576, Block 2097152, Kill|Attack 5242880,
        // Spell 16777216. Energie: bisher Chance x 100 (PoV 7 rechnet alte Trigger ohne "gain" genauso), Ruhezeiten wie 1.6.0.
        static readonly TriggerSpec[] Triggers =
        {
            new TriggerSpec("senf-on-kill", "On Kill", EvKill, 38, 5242880, 20f, 0.2f, "v2:general-combat",
                            "Each kill adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next spell next to it at the corpse, in turn.",
                            "Every ending is a beginning for someone."),
            new TriggerSpec("senf-when-struck", "When Struck", EvStruck, 23, 2097152, 25f, 2f, "v2:reflection",
                            "Each enemy hit that strikes you and is not blocked adds {gain} " + EnergyLink + ". At {energy} energy it triggers " +
                            "the next spell next to it, in turn, at most every {cooldown} s.",
                            "Pain is a messenger."),
            new TriggerSpec("senf-on-dodge", "On Dodge", EvDodge, 23, 2097152, 100f, 1f, "v2:dodge",
                            "Each dodge roll that avoids an enemy's hit adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next " +
                            "spell next to it, aimed at the attacker, in turn, at most every {cooldown} s.",
                            "Not there. Never there."),
            new TriggerSpec("senf-last-stand", "Last Stand", EvLastStand, 6, 2097152, 100f, 30f, "v2:health",
                            "When your health falls below 35%: adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next spell " +
                            "next to it, in turn, then rests {cooldown} s, shorter with rank and level.",
                            "The last stone of the wall holds longest.") { RankRest = true },
            new TriggerSpec("senf-on-stagger", "On Stagger", EvStagger, 7, 1048576, 100f, 1f, "v2:stagger",
                            "Each of your blows that staggers an enemy adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next " +
                            "spell next to it at that enemy, in turn, at most every {cooldown} s.",
                            "A stumble is an invitation."),
            new TriggerSpec("senf-kill-poisoned", "On Killing a Poisoned Enemy", EvKillPoison, 38, 5242880, 35f, 0.2f, "v2:poison",
                            "Each kill of a poisoned enemy adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next spell next to " +
                            "it at the corpse, in turn.",
                            "The venom finishes what the blade began."),
            new TriggerSpec("senf-kill-chilled", "On Killing a Chilled Enemy", EvKillChill, 38, 5242880, 35f, 0.2f, "v2:cold",
                            "Each kill of a chilled enemy adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next spell next to " +
                            "it at the corpse, in turn.",
                            "Frozen hearts break cleanly."),
            new TriggerSpec("senf-kill-shocked", "On Killing a Shocked Enemy", EvKillShock, 38, 5242880, 35f, 0.2f, "v2:shock",
                            "Each kill of a shocked enemy adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next spell next to " +
                            "it at the corpse, in turn.",
                            "The storm claims its due."),
            new TriggerSpec("senf-on-cast", "On Spell Cast", EvCast, 6, 16777216, 25f, 1.5f, "v2:spell",
                            "Each spell you cast by hand with a staff adds {gain} " + EnergyLink + "; spells cast by a meta gem add none. At " +
                            "{energy} energy it triggers the next spell next to it where you aim, in turn, at most every {cooldown} s.",
                            "One word, two spells."),
            new TriggerSpec("senf-on-sneak", "On Sneak Attack", EvSneak, 135, 1048576, 100f, 1f, "v2:stealth",
                            "Each sneak attack that hits an unaware enemy adds {gain} " + EnergyLink + ". At {energy} energy it triggers the next " +
                            "spell next to it at that enemy, in turn, at most every {cooldown} s.",
                            "They never hear the second step."),
            new TriggerSpec("senf-battle-rhythm", "Battle Rhythm", EvRhythm, 6, 1048576, 10f, 1f, "v2:attack-combo",
                            "While you are in combat, adds {gain} " + EnergyLink + " every 0.6 s without an action of your own. At {energy} " +
                            "energy it triggers the next spell next to it, in turn.",
                            "The drum does not ask for permission."),
            // 2.2.0 (PoVGemLevels.Gems22.cs): beim Besitzer des Gegners erkannt (RPC_Damage), per RPC zum Angreifer
            new TriggerSpec(DestinyId, "Ragnar's Destiny", EvDestiny, 7, 1048576, 25f, 0.5f, "v2:general-combat",
                            "Each of your hits against a boss, or against an enemy with more maximum health than you, adds {gain} " +
                            EnergyLink + ". At {energy} energy it triggers the next spell next to it at that enemy, in turn, at most every " +
                            "{cooldown} s.",
                            "Greater foes, greater sagas."),
            // 2.3.0 Stufe A (PoVGemLevels.Gems23.cs). Tags: Minion 128, Spell 16777216, Channeling 33554432. Ctx: Position 2, Weapon 4, Death 32.
            new TriggerSpec(DeathSongId, "Death-Song", EvMinionDeath, 34, 128, 50f, 0.5f, "v2:minions",
                            "Each of your minions that dies adds {gain} " + EnergyLink + ": bats, thralls, Living Steel, Fenrir's Pup and the " +
                            "like. Minions you send away do not count. At {energy} energy it triggers the next spell next to it at the " +
                            "corpse, in turn, at most every {cooldown} s.",
                            "Every ending has a tune."),
            new TriggerSpec(ChantId, "Seiðr Chant", EvChannel, 6, 16777216L | 33554432L, 20f, 1f, "v2:spell",
                            "While you hold a channelled attack or spell (Cyclone, Torch Breath, Rapid Thrusts, Flurry of Steel, Resonating " +
                            "Shield, Bonestorm, Rime Volley, Bond Beam), adds {gain} " + EnergyLink + " every 0.5 s. At {energy} energy it " +
                            "triggers the next spell next to it at the point you aim at, in turn, at most every {cooldown} s.",
                            "The staff hums, and the world leans closer."),
            // >>> 2.3 Stufe B: TriggerSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe B
            // >>> 2.3 Stufe C: TriggerSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // <<< 2.3 Stufe C
            // >>> 2.3 Stufe D: TriggerSpec (nur zwischen diesen zwei Zeilen einfuegen)
            // Runestone (PoVGemLevels.Gems23D.cs). Tag Construct 2147483648. Ctx: Target 1, Position 2, Weapon 4 (das Ereignis traegt
            // die Waffe wie bei Battle Rhythm, sonst passten Zauber mit Waffen-Grundschaden nicht daneben). Energie 100 je Puls:
            // jeder Puls loest einen Zauber aus, reihum. "less" steht in GemDef.Drawbacks (wird mit dem Rang kleiner).
            new TriggerSpec(RunestoneId, StoneName, EvRunestone, 7, TagConstruct, 100f, 0.2f, "v2:spell",
                            "Your first hit on an enemy raises a runestone beside it for {duration} s, one at a time. Every {every} s the " +
                            "stone triggers the next spell next to this gem, in turn, from where it stands, aimed at the nearest enemy within " +
                            "{radius} m of the stone. Those spells deal {less} less damage.",
                            "Carved once, read by every storm since.")
                .X("duration", 12f, false).X("every", 1.2f, false).X("radius", 15f, false).X("less", 0.3f, true),
            // <<< 2.3 Stufe D
        };

        static readonly Dictionary<object, TriggerSpec> triggerByDef = new Dictionary<object, TriggerSpec>();
        static readonly Dictionary<int, string> eventNames = new Dictionary<int, string>();
        static MethodInfo mCatT, mFire, mDamageNetHas, mEchoIs;
        static FieldInfo fDefTags, fDefCustomEvent, fEvKind, fEvCustom, fEvAttacker, fEvCrit, fEvBoss, fEvDeathMaxHp, fEvAction, fLastHit, fBackstab;
        static Type tTrigEvent, tEvent;
        static int triggersWorking, fireDepth;
        static float combatAt = -100f, rhythmAt, castAt = -100f;
        static int lastBlockFrame = -1;
        const string EventRpc = "senfdeckel_GemEvent";
        static object rpcOn;

        // ---------------------------------------------------------------- Defs (aus MakePackDefs)

        static void MakeTriggerDefs(List<object> fresh)
        {
            Type tCat = PoVGemLevelsPlugin.tCat;
            tTrigEvent = AccessTools.TypeByName("PassiveTree.Gems.TriggerEvent");
            mCatT = AccessTools.Method(tCat, "T");
            fDefTags = PovField(tGemDef, "Tags"); // 2.3.5: Feld (bis PoV 7.2.1) oder Property (ab 7.3.0)
            fDefCustomEvent = PovField(tGemDef, "CustomEvent"); // 2.0.0
            triggerMissing = TriggerBindMissing();
            if (triggerMissing != null)
            {
                // 2.3.5: laut und genau. Ohne die Defs verwirft PoV die Trigger-Gems der Spieler beim Laden.
                log.LogError("TRIGGER-GEMS FEHLEN: keiner der " + Triggers.Length + " Trigger-Gems wird angelegt, in PoV fehlt: " + triggerMissing +
                             ". PoV verwirft diese Gems beim Laden. Diesen Stand nicht mit echten Charakteren betreiben.");
                return;
            }
            foreach (TriggerSpec t in Triggers)
            {
                eventNames[t.Event] = t.Id;
                try
                {
                    object d = mCatFind.Invoke(null, new object[] { t.Id });
                    if (d == null)
                    {
                        // 2.0.0: eigenes Ereignis ueber Custom; PoVs Finish laesst die Tags eigener Ereignisse stehen
                        d = mCatT.Invoke(null, new object[] { t.Id, t.Name, Enum.ToObject(tTrigEvent, EvCustom), Enum.ToObject(tCtx, t.Provides), t.Glyph, t.Text });
                        fDefCustomEvent.SetValue(d, t.Id);
                        fDefTags.SetValue(d, Enum.ToObject(tTag, t.Tags));
                        mDefNum.Invoke(d, new object[] { "gain", t.Gain, false });
                        mDefNum.Invoke(d, new object[] { "energy", 100f, false });
                        mDefNum.Invoke(d, new object[] { "cooldown", t.Cooldown, false });
                        mDefNum.Invoke(d, new object[] { "capacity", 2f, false }); // wie PoVs Trigger
                        for (int i = 0; i < t.Extras.Count; i++) mDefNum.Invoke(d, new object[] { t.Extras[i], t.ExtraValues[i], t.ExtraPcts[i] }); // 2.3.0 Stufe D
                        if (fDefFlavor != null) fDefFlavor.SetValue(d, t.Flavor);
                        if (fDefNotInDrops != null) fDefNotInDrops.SetValue(d, false);
                        Unlock(d);
                        fresh.Add(d);
                    }
                    packFresh.Add(new KeyValuePair<object, object>(t, d));
                }
                catch (Exception e) { Fail("Trigger " + t.Id, e); }
            }
        }

        // 2.3.5: Was der Trigger-Anlage in PoV fehlt (null = nichts). Eigene Methode, damit Startmeldung und Offline-Test
        // (Pov730Test) dieselbe Pruefung nutzen. GE 2.3.4 nannte hier GemDef.Tags nicht, obwohl genau das unter 7.3.0 fehlte.
        static string triggerMissing;
        static string TriggerBindMissing()
        {
            var miss = new List<string>();
            if (mCatT == null) miss.Add("GemCatalog.T");
            if (tTrigEvent == null) miss.Add("TriggerEvent");
            else if (!Enum.IsDefined(tTrigEvent, EvCustom)) miss.Add("TriggerEvent.Custom");
            if (tCtx == null) miss.Add("Ctx");
            if (fDefTags == null) miss.Add("GemDef.Tags");
            else if (fDefTags is PropField && ((PropField)fDefTags).Setter == null) miss.Add("GemDef.Tags (Property ohne Setter)");
            if (fDefCustomEvent == null) miss.Add("GemDef.CustomEvent");
            return miss.Count == 0 ? null : string.Join(", ", miss.ToArray());
        }

        // ---------------------------------------------------------------- Ereignis bauen und an PoVs Fire geben

        static object NewEvent(int kind, Player me)
        {
            object ev = Activator.CreateInstance(tEvent);
            string name;
            eventNames.TryGetValue(kind, out name);
            fEvKind.SetValue(ev, Enum.ToObject(tTrigEvent, EvCustom));
            fEvCustom.SetValue(ev, name ?? ("senf-event-" + kind));
            fEvWeapon.SetValue(ev, me.GetCurrentWeapon());
            fEvPos.SetValue(ev, me.transform.position);
            return ev;
        }

        static void FireEvent(object ev)
        {
            try { mFire.Invoke(null, new[] { ev }); }
            catch (Exception e) { Fail("Trigger", e); }
        }

        static bool TriggersOn { get { return triggersWorking > 0 && mFire != null && tEvent != null; } }

        static bool GemHit(HitData hit)
        {
            if (hit == null || hit.m_skill == Skills.SkillType.None) return true;
            if (mEchoIs == null) return false;
            try { return (bool)mEchoIs.Invoke(null, new object[] { hit }); }
            catch (Exception) { return false; }
        }

        // ---------------------------------------------------------------- beim Besitzer des Gegners -> Angreifer

        static void SendEvent(Player attacker, int code, Character target, Vector3 pos, float maxHp)
        {
            ZDOID id = target != null ? target.GetZDOID() : ZDOID.None;
            if (ReferenceEquals(attacker, Player.m_localPlayer)) { OnGemEvent(0L, code, id, pos, maxHp); return; }
            ZDO zdo = zoneZdo != null ? zoneZdo(attacker) : null;
            EnsureRpc();
            if (zdo == null || ZRoutedRpc.instance == null) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), EventRpc, new object[] { code, id, pos, maxHp });
        }

        static void EnsureRpc()
        {
            ZRoutedRpc r = ZRoutedRpc.instance;
            if (r == null || ReferenceEquals(r, rpcOn)) return;
            r.Register<int, ZDOID, Vector3, float>(EventRpc, OnGemEvent);
            rpcOn = r;
        }

        // code: Ereignis (untere 16 Bit) und Zustaende (Bit 16 Gift, 17 Kaelte, 18 Blitz, 19 Boss)
        static void OnGemEvent(long sender, int code, ZDOID target, Vector3 pos, float maxHp)
        {
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || !TriggersOn) return;
            try
            {
                int kind = code & 0xFFFF, flags = code >> 16;
                bool boss = (flags & 8) != 0;
                if (kind == EvKill)
                {
                    foreach (int k in new[] { EvKill, (flags & 1) != 0 ? EvKillPoison : 0, (flags & 2) != 0 ? EvKillChill : 0, (flags & 4) != 0 ? EvKillShock : 0 })
                    {
                        if (k == 0) continue;
                        object ev = NewEvent(k, me);
                        fEvPos.SetValue(ev, pos);
                        fEvDeathMaxHp.SetValue(ev, maxHp);
                        fEvBoss.SetValue(ev, boss);
                        FireEvent(ev);
                    }
                    return;
                }
                Character t = null;
                if (!target.IsNone())
                    foreach (Character c in Character.GetAllCharacters()) // ZNetScene.FindInstance zieht SoftReferenceableAssets nach sich
                        if (c != null && c.GetZDOID() == target) { t = c; break; }
                if (t == null || t.IsDead()) return;
                object e = NewEvent(kind, me);
                fEvTarget.SetValue(e, t);
                fEvPos.SetValue(e, pos);
                fEvBoss.SetValue(e, boss);
                if (kind == EvSneak) fEvCrit.SetValue(e, true);
                if (kind == EvDestiny) // 2.2.0: Diagnose je Ausloesung
                    log.LogInfo("[Gem-Diag] Ragnar's Destiny: Weg Treffer gegen " + Utils.GetPrefabName(t.gameObject) + (boss ? " (Boss)" : " (max. Leben " +
                                maxHp.ToString("0") + " > deins " + me.GetMaxHealth().ToString("0") + ")") + ", Energie an PoV (GemRuntime.Fire), Kosten - (Trigger)");
                fEvAction.SetValue(e, Time.frameCount);
                combatAt = Time.time;
                FireEvent(e);
            }
            catch (Exception ex) { Fail("Trigger-RPC", ex); }
        }

        static bool IsPlayerFoe(Character c) { return c != null && !(c is Player) && !c.IsTamed(); }
        static bool Foe(Character me, Character c) { return IsPlayerFoe(c) && BaseAI.IsEnemy(me, c); }

        // Character.OnDeath (Prefix, beim Besitzer): Kill mit Zustaenden wie PoVs OnDeath -> PT_GemKill
        static void DeathPrefix(Character __instance)
        {
            if (!TriggersOn || !IsPlayerFoe(__instance) || fLastHit == null) return;
            try
            {
                ZDO zdo = zoneZdo(__instance);
                if (zdo == null || !zdo.IsOwner()) return;
                var hit = fLastHit.GetValue(__instance) as HitData;
                if (hit == null || GemHit(hit)) return;
                var attacker = hit.GetAttacker() as Player;
                if (attacker == null || !BaseAI.IsEnemy(attacker, __instance)) return;
                int flags = 0;
                if (HasStatus(__instance, SEMan.s_statusEffectPoison)) flags |= 1;
                if (HasStatus(__instance, SEMan.s_statusEffectFrost)) flags |= 2;
                if (HasStatus(__instance, SEMan.s_statusEffectLightning)) flags |= 4;
                if (__instance.IsBoss()) flags |= 8;
                SendEvent(attacker, EvKill | (flags << 16), null, __instance.GetCenterPoint(), __instance.GetMaxHealth());
            }
            catch (Exception e) { Fail("On Kill", e); }
        }

        static bool HasStatus(Character c, int hash)
        {
            if (mDamageNetHas != null)
            {
                try { return (bool)mDamageNetHas.Invoke(null, new object[] { c, hash }); }
                catch (Exception) { }
            }
            SEMan sem = c.GetSEMan();
            return sem != null && sem.HaveStatusEffect(hash);
        }

        // Character.AddStaggerDamage (Postfix, beim Besitzer): dieser Treffer hat das Taumeln ausgeloest
        static void StaggerPostfix(Character __instance, HitData hit, bool __result)
        {
            if (!__result || !TriggersOn || !IsPlayerFoe(__instance) || GemHit(hit)) return;
            try
            {
                var attacker = hit.GetAttacker() as Player;
                if (attacker == null || !BaseAI.IsEnemy(attacker, __instance)) return;
                SendEvent(attacker, EvStagger | ((__instance.IsBoss() ? 8 : 0) << 16), __instance, __instance.transform.position, 0f);
            }
            catch (Exception e) { Fail("On Stagger", e); }
        }

        // Character.RPC_Damage: Valheims Schleichangriff setzt m_backstabTime (beim Besitzer des Gegners); dazu On Dodge
        static void SneakPrefix(Character __instance, HitData hit, out float __state)
        {
            __state = 0f;
            if (!TriggersOn || __instance == null) return;
            try
            {
                if (fBackstab != null) __state = (float)fBackstab.GetValue(__instance);
                // On Dodge: der eigene Spieler weicht aus (RPC_Damage endet dann gleich)
                if (ReferenceEquals(__instance, Player.m_localPlayer) && hit != null && hit.m_dodgeable && __instance.IsDodgeInvincible())
                {
                    Character a = hit.GetAttacker();
                    if (Foe(__instance, a))
                    {
                        Player me = Player.m_localPlayer;
                        object ev = NewEvent(EvDodge, me);
                        fEvTarget.SetValue(ev, a);
                        fEvAttacker.SetValue(ev, a);
                        fEvIncoming.SetValue(ev, hit.m_damage);
                        fEvHasIncoming.SetValue(ev, true);
                        fEvAction.SetValue(ev, Time.frameCount);
                        combatAt = Time.time;
                        FireEvent(ev);
                    }
                }
            }
            catch (Exception e) { Fail("On Dodge", e); }
        }

        static void SneakPostfix(Character __instance, HitData hit, float __state)
        {
            if (!TriggersOn || fBackstab == null || __instance == null || hit == null) return;
            try
            {
                float now = (float)fBackstab.GetValue(__instance);
                if (Mathf.Approximately(now, __state) || !IsPlayerFoe(__instance) || GemHit(hit)) return;
                var attacker = hit.GetAttacker() as Player;
                if (attacker == null || !BaseAI.IsEnemy(attacker, __instance)) return;
                SendEvent(attacker, EvSneak | ((__instance.IsBoss() ? 8 : 0) << 16), __instance, hit.m_point, 0f);
            }
            catch (Exception e) { Fail("On Sneak Attack", e); }
        }

        // ---------------------------------------------------------------- beim eigenen Spieler

        // Humanoid.BlockAttack: ein geblockter Treffer loest When Struck nicht aus
        static void BlockPostfix(Humanoid __instance, bool __result)
        {
            if (__result && ReferenceEquals(__instance, Player.m_localPlayer)) { lastBlockFrame = Time.frameCount; combatAt = Time.time; }
        }

        // Character.ApplyDamage beim eigenen Spieler: When Struck und Last Stand
        static void HurtPrefix(Character __instance, out float __state)
        {
            __state = ReferenceEquals(__instance, Player.m_localPlayer) ? __instance.GetHealth() : -1f;
        }

        static void HurtPostfix(Character __instance, HitData hit, float __state)
        {
            if (__state < 0f || !TriggersOn || hit == null) return;
            try
            {
                Player me = Player.m_localPlayer;
                if (me == null || me.IsDead()) return;
                Character a = hit.GetAttacker();
                bool foe = Foe(me, a);
                if (foe) combatAt = Time.time;
                float max = me.GetMaxHealth(), hp = me.GetHealth();
                if (foe && __state - hp > 0f && lastBlockFrame != Time.frameCount)
                {
                    object ev = NewEvent(EvStruck, me);
                    fEvTarget.SetValue(ev, a);
                    fEvAttacker.SetValue(ev, a);
                    fEvIncoming.SetValue(ev, hit.m_damage);
                    fEvHasIncoming.SetValue(ev, true);
                    fEvAction.SetValue(ev, Time.frameCount);
                    FireEvent(ev);
                }
                if (max > 0f && __state >= max * 0.35f && hp < max * 0.35f)
                {
                    object ev = NewEvent(EvLastStand, me);
                    fEvAction.SetValue(ev, Time.frameCount);
                    FireEvent(ev);
                }
            }
            catch (Exception e) { Fail("When Struck/Last Stand", e); }
        }

        // Humanoid.StartAttack beim eigenen Spieler mit einem Stab (Elementar- oder Blutmagie): On Spell Cast, wo man hinzielt.
        // 2.0.0 Deckel gegen Ketten (PoV 7 hat 41 echte Zauber): nichts, waehrend PoVs GemRuntime.Fire laeuft (ein Trigger
        // zaubert gerade), hoechstens ein Zauber je 0,3 s; dazu die Ruhezeit des Triggers (1,5 s) und 4 Zauber bis zur Energie.
        static void CastPostfix(Humanoid __instance, bool __result)
        {
            if (!__result || !TriggersOn || !ReferenceEquals(__instance, Player.m_localPlayer)) return;
            if (fireDepth > 0 || Time.time - castAt < CastGap) return;
            try
            {
                ItemDrop.ItemData w = __instance.GetCurrentWeapon();
                if (w == null || w.m_shared == null) return;
                Skills.SkillType s = w.m_shared.m_skillType;
                if (s != Skills.SkillType.ElementalMagic && s != Skills.SkillType.BloodMagic) return;
                castAt = Time.time;
                Player me = (Player)__instance;
                Vector3 eye = me.GetEyePoint(), dir = me.GetLookDir();
                Vector3 at = eye + dir * 12f;
                Character aimed = null;
                RaycastHit rh;
                if (Physics.Raycast(eye + dir * 1.5f, dir, out rh, 30f, castMask))
                {
                    at = rh.point;
                    aimed = rh.collider != null ? rh.collider.GetComponentInParent<Character>() : null;
                }
                object ev = NewEvent(EvCast, me);
                fEvPos.SetValue(ev, at);
                if (Foe(me, aimed) && !aimed.IsDead()) fEvTarget.SetValue(ev, aimed);
                fEvAction.SetValue(ev, Time.frameCount);
                combatAt = Time.time;
                FireEvent(ev);
            }
            catch (Exception e) { Fail("On Spell Cast", e); }
        }

        static int castMask;

        // 2.0.0: GemRuntime.Fire klammern (Prefix/Finalizer), damit On Spell Cast waehrend eines ausgeloesten Zaubers nichts zaehlt
        static void FireDepthPrefix() { fireDepth++; }
        static void FireDepthFinalizer() { if (fireDepth > 0) fireDepth--; }

        // GemRuntime.Fire (Postfix): eigene Treffer, Bloecke, Paraden zaehlen als Kampf (Battle Rhythm)
        static void FireSeenPostfix(object ev)
        {
            if (ev == null || fEvKind == null) return;
            int k = Convert.ToInt32(fEvKind.GetValue(ev));
            if (k >= 1 && k <= 4) combatAt = Time.time;
        }

        // Battle Rhythm: im Kampf (Treffer gegeben, genommen, geblockt oder ausgewichen in den letzten 5 s) alle 0,6 s ein
        // Ereignis mit "gain" Energie (2.0.0: 10 je Takt, bei 100 nach 6 s; Rang, Level und Surging Current fuellen schneller).
        static void RhythmTick()
        {
            if (!TriggersOn || Time.time < rhythmAt) return;
            rhythmAt = Time.time + RhythmStep;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || Time.time - combatAt > 5f) return;
            object ev = NewEvent(EvRhythm, me);
            fEvAction.SetValue(ev, Time.frameCount);
            FireEvent(ev);
        }

        // Ruhezeit-Faktor eigener Trigger mit RankRest: PoVs Rangfaktor (Rang 5 = 1,4; Level darueber hoeher)
        static float RankRestScale(object def, object gi)
        {
            TriggerSpec t;
            if (def == null || !triggerByDef.TryGetValue(def, out t) || !t.RankRest || mRank == null) return 1f;
            try { return 1f / Mathf.Max(1f, Convert.ToSingle(mRank.Invoke(null, new object[] { 1f, EffRank(gi) }))); }
            catch (Exception) { return 1f; }
        }

        // ---------------------------------------------------------------- Einbau

        static string InitTriggers(Harmony harmony, List<string> failed, Type tRuntime)
        {
            if (triggerByDef.Count == 0) return "Trigger 0/" + Triggers.Length;
            tEvent = AccessTools.TypeByName("PassiveTree.Gems.GemEvent");
            if (tEvent != null)
            {
                fEvKind = PovField(tEvent, "Kind");
                fEvCustom = PovField(tEvent, "Custom"); // 2.0.0
                fEvAttacker = PovField(tEvent, "Attacker");
                fEvCrit = PovField(tEvent, "Crit");
                fEvBoss = PovField(tEvent, "Boss");
                fEvDeathMaxHp = PovField(tEvent, "DeathMaxHp");
                fEvAction = PovField(tEvent, "Action");
            }
            if (tRuntime != null) mFire = AccessTools.Method(tRuntime, "Fire", new[] { tEvent });
            Type tNet = AccessTools.TypeByName("PassiveTree.DamageNet");
            if (tNet != null) mDamageNetHas = AccessTools.Method(tNet, "Has", new[] { typeof(Character), typeof(int) });
            Type tCombat = AccessTools.TypeByName("PassiveTree.Combat");
            Type tEcho = tCombat != null ? tCombat.GetNestedType("Echo", BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (tEcho != null) mEchoIs = AccessTools.Method(tEcho, "Is", new[] { typeof(HitData) });
            fLastHit = PovField(typeof(Character), "m_lastHit");
            fBackstab = PovField(typeof(Character), "m_backstabTime");
            if (fBackstab != null && fBackstab.FieldType != typeof(float)) fBackstab = null;
            castMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "character", "character_net", "vehicle");
            bool core = mFire != null && fEvKind != null && fEvCustom != null && fEvAttacker != null && fEvCrit != null && fEvBoss != null &&
                        fEvDeathMaxHp != null && fEvAction != null && fEvTarget != null && fEvPos != null && fEvWeapon != null && fEvIncoming != null &&
                        fEvHasIncoming != null && zoneZdo != null;
            if (!core)
            {
                failed.Add("GemRuntime.Fire/GemEvent fehlt (Trigger ohne Wirkung)");
                return "Trigger 0/" + Triggers.Length + " (PoV passt nicht)";
            }
            int before = failed.Count;
            MethodInfo mDeath = AccessTools.Method(typeof(Character), "OnDeath", Type.EmptyTypes);
            MethodInfo mStagger = AccessTools.Method(typeof(Character), "AddStaggerDamage", new[] { typeof(float), typeof(Vector3), typeof(HitData) });
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
            MethodInfo mApply = AccessTools.Method(typeof(Character), "ApplyDamage");
            MethodInfo mBlock = AccessTools.Method(typeof(Humanoid), "BlockAttack", new[] { typeof(HitData), typeof(Character) });
            MethodInfo mStart = AccessTools.Method(typeof(Humanoid), "StartAttack", new[] { typeof(Character), typeof(bool) });
            if (mDeath != null) Try(failed, "Character.OnDeath (On Kill)", delegate { harmony.Patch(mDeath, Hm("DeathPrefix")); });
            else failed.Add("Character.OnDeath fehlt (Kill-Trigger ohne Wirkung)");
            if (mStagger != null && mStagger.ReturnType == typeof(bool)) Try(failed, "Character.AddStaggerDamage (On Stagger)", delegate { harmony.Patch(mStagger, null, Hm("StaggerPostfix")); });
            else failed.Add("Character.AddStaggerDamage fehlt (On Stagger ohne Wirkung)");
            if (mRpcDamage != null) Try(failed, "Character.RPC_Damage (On Sneak Attack, On Dodge)", delegate { harmony.Patch(mRpcDamage, Hm("SneakPrefix"), Hm("SneakPostfix")); });
            if (fBackstab == null) failed.Add("Character.m_backstabTime fehlt (On Sneak Attack ohne Wirkung)");
            if (mApply != null) Try(failed, "Character.ApplyDamage (When Struck, Last Stand)", delegate { harmony.Patch(mApply, Hm("HurtPrefix"), Hm("HurtPostfix")); });
            if (mBlock != null) Try(failed, "Humanoid.BlockAttack (When Struck)", delegate { harmony.Patch(mBlock, null, Hm("BlockPostfix")); });
            if (mStart != null) Try(failed, "Humanoid.StartAttack (On Spell Cast)", delegate { harmony.Patch(mStart, null, Hm("CastPostfix")); });
            else failed.Add("Humanoid.StartAttack fehlt (On Spell Cast ohne Wirkung)");
            Try(failed, "GemRuntime.Fire (Kampf, Ketten-Deckel)", delegate
            {
                harmony.Patch(mFire, Hm("FireDepthPrefix"), Hm("FireSeenPostfix"), null, Hm("FireDepthFinalizer"), null);
            });
            triggersWorking = triggerByDef.Count;
            return "Trigger " + triggersWorking + "/" + Triggers.Length + " auf Energie" + (failed.Count > before ? " (teilweise)" : "");
        }
    }
}
