// PoV Gem Extensions 2.3.0, Stufe B (06.12.2026, Auftrag der GE-Sitzung, Entwurf Docs\SkillGems-2.3-Entwurf.md, Tabelle "Stufe B"):
// Herolde und Minions, 8 Gems.
// - Thunder Skald, Rime Skald, Ember Skald: Zonen-Auren nur fuer den Traeger (ZoneKind.Skald*, nichts im Zonen-Text des ZDO).
//   Zusatzschaden am eigenen Treffer beim Angreifer (Character.Damage, Prioritaet 301: nach PoVs Skalierung mit 400, vor den
//   Nachbar-Treffern der Stufe A mit 300, deren Kopien den Zusatz so mitnehmen). Kill-Wirkung: der Besitzer des Ziels erkennt den
//   Tod (Character.OnDeath: geschockt = Status Lightning, unterkuehlt/gefroren = Status Frost wie PoVs DamageNet, Ueberschuss aus
//   Character.ApplyDamage) und meldet ihn dem Spieler des letzten Treffers (RPC senfdeckel_GemSkald), wenn dessen ZDO einen Herold
//   meldet (senf.skald). Blitze ueber GemHits.Deal, Zerspringen als fester Treffer wie Skadi's Mark, Brennen ueber GemHits.DealPeriodic.
// - Berg-, Muspel-, Hrim-, Elding-Golem: Klone von Valheims StoneGolem (0,4-fach, wach, zahm, folgt, ohne Beute, PoV-Minion-Marke).
//   Die Klone sind nicht dauerhaft (ZNetView.m_persistent = false): Valheim speichert sie nie, der Server raeumt sie beim Abmelden
//   des Halters ab (ZDOMan.RemoveOrphanNonPersistentZDOS), der Halter selbst, wenn sie aus seinem Bereich fallen
//   (ZNetScene.RemoveObjects), und sie wechseln nie den Besitzer (ZDOMan.ReleaseNearbyZDOS fasst nur dauerhafte an).
//   Ein Golem je Sorte, hoechstens zwei; der Buff laeuft beim Halter, solange sein Golem lebt (Sekundentakt).
//   Die Angriffe des Klons sind eigene Kopien der StoneGolem-Angriffe ohne Holz- und Spitzhackenschaden (GolemItems): er faellt
//   keine Baeume und bricht keine Felsen, also liegt durch ihn nichts auf dem Boden.
// - Ember Wights: Klone von Valheims Bat wie PoVs Night Brood (GemSummons), mit Glut-Optik, auf Zeit.
// Schlag und Biss stehen als Zahl im ZDO der Kreatur und ersetzen den Schaden beim Besitzer des Ziels (wie Fenrir's Pup).
// Je Ausloesung eine Zeile "[Gem-Diag]". Keine Beute, nichts auf den Boden.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        // ---------------------------------------------------------------- Daten

        internal const string SkaldThunderId = "senf-herald-thunder", SkaldIceId = "senf-herald-ice", SkaldAshId = "senf-herald-ash",
                              GolemBergId = "senf-golem-berg", GolemMuspelId = "senf-golem-muspel", GolemHrimId = "senf-golem-hrim",
                              GolemEldingId = "senf-golem-elding", WightsId = "senf-ember-wights";
        internal static readonly string[] SkaldIds = { SkaldThunderId, SkaldIceId, SkaldAshId };
        internal static readonly string[] SkaldNames = { "Thunder Skald", "Rime Skald", "Ember Skald" };
        internal static readonly string[] GolemIds = { GolemBergId, GolemMuspelId, GolemHrimId, GolemEldingId };
        internal static readonly string[] GolemNames = { "Berg-Golem", "Muspel-Golem", "Hrim-Golem", "Elding-Golem" };
        // Prefab-Namen: 0 bis 3 die Golems, 4 der Wicht (MinionKindOf liest die Sorte aus dem Namen der Kreatur)
        internal static readonly string[] MinionPrefabs = { "Senf_GolemBerg", "Senf_GolemMuspel", "Senf_GolemHrim", "Senf_GolemElding", "Senf_EmberWight" };
        internal const string WightName = "Ember Wight";
        internal const float GolemScale = 0.4f, WightScale = 0.8f, StormTime = 3f, AshTime = 4f, SkaldHold = 3f, GolemRecall = 30f, GolemHold = 2.5f,
                             GolemOffGrace = 5f, MinionHitsEvery = 10f, GolemReach = 0.5f;
        internal const int GolemMax = 2, KindWight = 4;
        const string SkaldRpc = "senfdeckel_GemSkald", SkaldMaskKey = "senf.skald", MinionHitKey = "senf.b23.hit";
        const int CueSkaldShatter = 10, CueSkaldFire = 37, CueSkaldCorpse = 38, CueMinionCall = 40, CueSkaldBladeFire = 67; // PoV WaveFx.Cue (7.2.1)
        static readonly string[] SkaldWords = { "Blitz", "Frost", "Feuer" };
        static readonly string[] GolemTips =
        {
            "you and your golem regenerate health while it lives.", "you deal more damage while your golem lives.",
            "you have more critical strike chance while your golem lives.", "you have more attack and cast speed while your golem lives."
        };
        static readonly string[] MinionTypes = { "Wucht", "Feuer", "Frost", "Blitz", "Feuer und Geist" };

        // ---------------------------------------------------------------- rein (offline getestet)

        internal static int SkaldKind(string id) { return id == null ? -1 : Array.IndexOf(SkaldIds, id); }
        internal static int GolemKind(string id) { return id == null ? -1 : Array.IndexOf(GolemIds, id); }

        // Herolde: Treffer mit der passenden Schadensart machen add ihres ganzen Schadens zusaetzlich in dieser Art
        internal static float SkaldExtra(float typed, float total, float add)
        {
            return typed > 0f && total > 0f && add > 0f ? total * add : 0f;
        }

        // Nur echte Treffer (PlayerHit 2, Undefined 0): DoT-Ticks (Burning, Freezing, Poisoned ...) und Umwelt zaehlen nicht als Treffer
        internal static bool DirectHit(int hitType) { return hitType == 2 || hitType == 0; }

        // Tod eines Gegners, wie ihn der Besitzer meldet: Bit 1 geschockt, 2 unterkuehlt oder gefroren, 4 letzter Treffer war ein DoT, 8 Boss
        internal static int SkaldFlags(bool shocked, bool chilled, bool periodic, bool boss)
        {
            return (shocked ? 1 : 0) | (chilled ? 2 : 0) | (periodic ? 4 : 0) | (boss ? 8 : 0);
        }

        // mask: Herolde des Angreifers (Bit 1 Thunder, 2 Rime, 4 Ember). Ember braucht Ueberschuss aus einem echten Treffer (kein DoT,
        // sonst liesse das eigene Brennen neue Braende entstehen).
        internal static bool SkaldWants(int mask, int flags, float overkill)
        {
            return ((mask & 1) != 0 && (flags & 1) != 0) || ((mask & 2) != 0 && (flags & 2) != 0) || ((mask & 4) != 0 && overkill > 0f && (flags & 4) == 0);
        }

        // Ueberschuss des toedlichen Treffers, hoechstens das maximale Leben des Toten: Hinrichtungen und Zeit-Tod arbeiten mit
        // Riesentreffern (CharacterTimedDestruction 99999, PoVs MinionSacrifice 1000000), die sonst alles im Umkreis verbrennen wuerden.
        internal static float Overkill(float healthBefore, float dealt, float maxHealth)
        {
            if (!(healthBefore > 0f) || !(dealt > healthBefore)) return 0f;
            return Mathf.Min(dealt - healthBefore, Mathf.Max(0f, maxHealth));
        }

        internal static float StormGap(float seconds, int bolts) { return Mathf.Max(0.1f, seconds) / Mathf.Max(1, bolts); }

        // Rime Skald: share des maximalen Lebens des Toten, hoechstens 25 % des eigenen (wie die Marken), Bosse die Haelfte
        internal static float RimeBurst(float deadMaxHp, float share, float victimMaxHp, bool boss)
        {
            return MarkBurst(deadMaxHp, share, 1f, victimMaxHp) * (boss ? 0.5f : 1f);
        }

        // Darf ein Golem gerufen werden? 0 ja, 1 diese Sorte lebt schon, 2 es leben schon max Golems
        internal static int GolemRoom(int alive, bool sameKind, int max) { return sameKind ? 1 : alive >= max ? 2 : 0; }

        // Sorte einer Kreatur aus ihrem Objektnamen ("Senf_GolemHrim(Clone)"): 0 bis 3 Golems, 4 Wicht, sonst -1
        internal static int MinionKindOf(string objectName)
        {
            if (objectName == null || !objectName.StartsWith("Senf_", StringComparison.Ordinal)) return -1;
            for (int k = 0; k < MinionPrefabs.Length; k++) if (objectName.StartsWith(MinionPrefabs[k], StringComparison.Ordinal)) return k;
            return -1;
        }

        // Schlag der Golems nach Sorte (Wucht, Feuer, Frost, Blitz), Biss der Wichte je zur Haelfte Feuer und Geist
        internal static HitData.DamageTypes MinionStrike(int kind, float amount)
        {
            var d = new HitData.DamageTypes();
            float a = Mathf.Max(0f, amount);
            switch (kind)
            {
                case 1: d.m_fire = a; break;
                case 2: d.m_frost = a; break;
                case 3: d.m_lightning = a; break;
                case KindWight: d.m_fire = a * 0.5f; d.m_spirit = a * 0.5f; break;
                default: d.m_blunt = a; break;
            }
            return d;
        }

        // ---------------------------------------------------------------- Zustand (Unity-Typen nur in G23BRt, siehe G22Rt)

        sealed class GolemState
        {
            public Character C; public MonsterAI Ai; public int Kind, Rank; public string Id, Name, Key, Payload; public object Def;
            public float Value, Cooldown, Born, Off, Healed, Life, Strike; public bool Died;
        }
        sealed class StormState
        {
            public float Until, Next, Gap, Radius, Dealt; public int Left, Rank, Hits; public HitData.DamageTypes D; public object Node;
            public readonly HashSet<Character> Struck = new HashSet<Character>();
        }
        sealed class AshState { public Character C; public float PerSec, Until, Next; }

        static class G23BRt
        {
            internal static readonly List<GolemState> golems = new List<GolemState>();
            internal static readonly List<Character> wights = new List<Character>();
            internal static readonly List<AshState> burns = new List<AshState>();
            internal static readonly Dictionary<ZDOID, float> boltAt = new Dictionary<ZDOID, float>();
            internal static readonly Dictionary<Character, float> overkill = new Dictionary<Character, float>();
            internal static readonly GameObject[] prefabs = new GameObject[5];
            internal static readonly Dictionary<string, GameObject> items = new Dictionary<string, GameObject>(); // Angriffe der Golems (Kopien)
            internal static StormState storm;
            internal static Player maskFor;
            internal static ZNet net;

            internal static void Clear()
            {
                golems.Clear(); wights.Clear(); burns.Clear(); boltAt.Clear(); overkill.Clear();
                storm = null; maskFor = null;
            }
        }

        static readonly float[] skaldAdd = new float[3], skaldShare = new float[3], skaldRadius = new float[3], skaldSeen = { -100f, -100f, -100f };
        static readonly object[] skaldNode = new object[3];
        static readonly int[] skaldRank = new int[3];
        static readonly int[] minionHits = new int[5];
        static readonly float[] minionDealt = new float[5], minionHitsAt = new float[5];
        static int skaldTargets = 4, skaldMask, skaldMaskSent = -1, ashHits;
        static float ashDealt, minionBeat;
        static bool skaldOn23B, golemsOn23B, wightsOn23B, ashNear, inSkald23B;
        static object statCrit23B, statCast23B, rpc23BOn;
        static MethodInfo mStatusHide23B;

        // ---------------------------------------------------------------- Einbau (aus InitEffects)

        static string InitGems23B(Harmony harmony, List<string> failed)
        {
            int before = failed.Count, skalds = 0, golems = 0;
            foreach (string id in SkaldIds) if (auraById.ContainsKey(id)) skalds++;
            wightsOn23B = false;
            foreach (KeyValuePair<object, EffectSpec> kv in effectByDef)
            {
                if (GolemKind(kv.Value.Id) >= 0) golems++;
                if (kv.Value.Id == WightsId) wightsOn23B = true;
            }
            skaldOn23B = skalds > 0;
            golemsOn23B = golems > 0;
            statCrit23B = ParseStat("CritChance");
            statCast23B = ParseStat("CastSpeedPct");
            Type tTimed = AccessTools.TypeByName("PassiveTree.TimedStatus");
            mStatusHide23B = tTimed != null ? AccessTools.Method(tTimed, "Hide", new[] { typeof(string) }) : null;
            if (fLastHit == null) fLastHit = AccessTools.Field(typeof(Character), "m_lastHit"); // sonst erst mit den Triggern gebunden

            MethodInfo mDamage = AccessTools.Method(typeof(Character), "Damage", new[] { typeof(HitData) });
            MethodInfo mApply = AccessTools.Method(typeof(Character), "ApplyDamage");
            MethodInfo mOnDeath = AccessTools.Method(typeof(Character), "OnDeath");
            MethodInfo mRpcDamage = AccessTools.Method(typeof(Character), "RPC_Damage", new[] { typeof(long), typeof(HitData) });
            if (skaldOn23B)
            {
                if (mDamage == null) failed.Add("Character.Damage fehlt (Herolde ohne Zusatzschaden)");
                else
                {
                    // 301: nach PoVs Skalierung (400), vor Hit23Prefix (300), damit dessen Nachbar-Treffer den Zusatz mitnehmen
                    var late = Hm("Skald23BHitPrefix");
                    late.priority = 301;
                    Try(failed, "Character.Damage (Herolde)", delegate { harmony.Patch(mDamage, late); });
                }
                if (mApply == null) failed.Add("Character.ApplyDamage fehlt (Ember Skald ohne Ueberschuss)");
                else Try(failed, "Character.ApplyDamage (Ember Skald)", delegate { harmony.Patch(mApply, Hm("Skald23BApplyPrefix"), Hm("Skald23BApplyPostfix")); });
                if (fLastHit == null) failed.Add("Character.m_lastHit fehlt (Herolde ohne Kill-Wirkung)");
                if (mDeal == null || mWeaponBase == null || mEnemiesNear == null) failed.Add("PoV GemHits.Deal/WeaponBase/EnemiesNear fehlt (Thunder Skald ohne Blitze)");
                if (mDealPeriodic == null) failed.Add("PoV GemHits.DealPeriodic fehlt (Ember Skald ohne Brennen)");
            }
            if (skaldOn23B || golemsOn23B)
            {
                if (mOnDeath == null) failed.Add("Character.OnDeath fehlt (Herolde ohne Kill-Wirkung, Golems ohne Ruhezeit)");
                else Try(failed, "Character.OnDeath (Stufe B)", delegate { harmony.Patch(mOnDeath, Hm("Death23BPrefix")); });
            }
            if (golemsOn23B || wightsOn23B)
            {
                if (mContentPrefab == null) failed.Add("PoV Content.Prefab fehlt (Golems und Ember Wights rufen nichts)");
                else
                {
                    MethodInfo mSceneAwake = AccessTools.Method(typeof(ZNetScene), "Awake");
                    if (mSceneAwake != null) Try(failed, "ZNetScene.Awake (Golems, Wichte)", delegate { harmony.Patch(mSceneAwake, null, Hm("Scene23BPostfix")); });
                    if (ZNetScene.instance != null) Scene23BPostfix(ZNetScene.instance);
                }
                if (mRpcDamage == null) failed.Add("Character.RPC_Damage fehlt (Schlag der Golems und Biss der Wichte bleiben Valheims Werte)");
                else
                {
                    // vor PackDamagePrefix (First): erst der Schlag, dann War Cry und Death Mark darauf
                    var first = Hm("Minion23BHitPrefix");
                    first.priority = Priority.First + 1;
                    Try(failed, "Character.RPC_Damage (Golems, Wichte)", delegate { harmony.Patch(mRpcDamage, first); });
                }
                if (golemsOn23B && (mReceived == null || mEncode == null || cMod == null)) failed.Add("PoV GemAuras.Received/Encode fehlt (Golem-Buffs ohne Wirkung)");
                if (golemsOn23B && (statDamage == null || statCrit23B == null || statAttackSpeed == null || statCast23B == null))
                    failed.Add("PoV-Stat DamagePct/CritChance/AttackSpeedPct/CastSpeedPct fehlt (ein Golem-Buff ohne Wirkung)");
            }
            return "Skill-Gems 2.3 Stufe B: Herolde " + skalds + "/3, Golems " + golems + "/4, Ember Wights " + (wightsOn23B ? "an" : "AUS") +
                   (failed.Count > before ? " (teilweise)" : "");
        }

        static void EnsureRpc23B()
        {
            ZRoutedRpc r = ZRoutedRpc.instance;
            if (r == null || ReferenceEquals(r, rpc23BOn)) return;
            r.Register<int, ZDOID, Vector3, Vector3>(SkaldRpc, OnSkald23B);
            rpc23BOn = r;
        }

        // ---------------------------------------------------------------- Herolde: Aura-Puls (aus ZonePulse)

        // Wert und Knoten merken; ohne Puls laufen sie nach 3 s aus (Gems23BTick). add ist ZoneNow (wie der Tooltip), share waechst
        // wie jeder Aura-Wert mit GemAuras.Strength, der Radius kommt aus GemAuras.Radius (Flaeche).
        static void Skald23BPulse(string id, object node, object def, float add, float strength, float radius)
        {
            int k = SkaldKind(id);
            if (k < 0) return;
            skaldNode[k] = node;
            skaldAdd[k] = Mathf.Clamp(add, 0f, 1f);
            skaldShare[k] = Mathf.Max(0f, AuraNow(def, "share", strength));
            skaldRadius[k] = Mathf.Clamp(radius, 1f, 40f);
            if (k == 0) skaldTargets = Mathf.Clamp(Mathf.RoundToInt(P(def, "targets")), 1, 12);
            object gi = nodeGem(node);
            skaldRank[k] = gi != null ? EffRank(gi) : 0;
            skaldSeen[k] = Time.time;
        }

        // ---------------------------------------------------------------- Herolde: Zusatzschaden beim Angreifer

        // Character.Damage (Prefix, Prioritaet 301)
        static void Skald23BHitPrefix(Character __instance, HitData hit)
        {
            if (skaldMask == 0 || inSkald23B || inCopy23 || __instance == null || hit == null || __instance is Player) return;
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead()) return;
            try
            {
                if (hit.m_attacker != me.GetZDOID() || !DirectHit((int)hit.m_hitType) || !BaseAI.IsEnemy(me, __instance)) return;
                HitData.DamageTypes d = hit.m_damage;
                float total = d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
                for (int k = 0; k < 3; k++)
                {
                    if ((skaldMask & (1 << k)) == 0) continue;
                    float extra = SkaldExtra(k == 0 ? d.m_lightning : k == 1 ? d.m_frost : d.m_fire, total, skaldAdd[k]);
                    if (!(extra > 0f)) continue;
                    if (k == 0) hit.m_damage.m_lightning += extra; else if (k == 1) hit.m_damage.m_frost += extra; else hit.m_damage.m_fire += extra;
                    log.LogInfo("[Gem-Diag] " + SkaldNames[k] + " L" + skaldRank[k] + ": Weg " + SkaldWords[k] + "treffer gegen " + Utils.GetPrefabName(__instance.gameObject) +
                                ", Treffer 1, Schaden +" + extra.ToString("0.#", Inv) + " " + SkaldWords[k] + " (" + Pct(skaldAdd[k]) + " von " + total.ToString("0.#", Inv) +
                                "), Kosten Reserve");
                }
            }
            catch (Exception e) { Fail("Herolde (Treffer)", e); }
        }

        // ---------------------------------------------------------------- Herolde: Tod beim Besitzer des Ziels

        // Character.ApplyDamage (Prefix/Postfix, Besitzer): Ueberschuss des toedlichen Treffers fuer Ember Skald. Der Tod selbst folgt
        // erst im naechsten Physik-Takt (Character.CheckDeath), also nach diesem Postfix.
        static void Skald23BApplyPrefix(Character __instance, out float __state)
        {
            __state = -1f;
            if (!ashNear || __instance == null || __instance is Player) return;
            try { __state = __instance.GetHealth(); }
            catch (Exception) { __state = -1f; }
        }

        static void Skald23BApplyPostfix(Character __instance, HitData hit, float __state)
        {
            if (!(__state > 0f) || __instance == null || hit == null) return;
            try
            {
                if (__instance.GetHealth() > 0f) return;
                float over = Overkill(__state, hit.GetTotalDamage(), __instance.GetMaxHealth());
                if (!(over > 0f)) return;
                if (G23BRt.overkill.Count > 64) G23BRt.overkill.Clear();
                G23BRt.overkill[__instance] = over;
            }
            catch (Exception e) { Fail("Ember Skald (Ueberschuss)", e); }
        }

        // Character.OnDeath (Prefix): Tod des eigenen Golems (Ruhezeit), sonst Kill-Meldung an den Spieler des letzten Treffers
        static void Death23BPrefix(Character __instance)
        {
            if (__instance == null || zoneZdo == null) return;
            try
            {
                foreach (GolemState g in G23BRt.golems) if (ReferenceEquals(g.C, __instance)) { g.Died = true; return; }
                float over = 0f;
                if (G23BRt.overkill.Count > 0 && G23BRt.overkill.TryGetValue(__instance, out over)) G23BRt.overkill.Remove(__instance);
                if (!skaldOn23B || fLastHit == null || !IsPlayerFoe(__instance)) return;
                ZDO zdo = zoneZdo(__instance);
                if (zdo == null || !zdo.IsOwner()) return;
                var hit = fLastHit.GetValue(__instance) as HitData;
                var by = hit != null ? hit.GetAttacker() as Player : null;
                if (by == null || !BaseAI.IsEnemy(by, __instance)) return;
                ZDO pz = zoneZdo(by);
                int mask = pz != null ? pz.GetInt(SkaldMaskKey, 0) : 0;
                if (mask == 0) return;
                int flags = SkaldFlags(HasStatus(__instance, SEMan.s_statusEffectLightning), HasStatus(__instance, SEMan.s_statusEffectFrost),
                                       !DirectHit((int)hit.m_hitType), __instance.IsBoss());
                if (!SkaldWants(mask, flags, over)) return;
                Vector3 foot = __instance.transform.position;
                SendSkald(by, flags, __instance.GetZDOID(), foot, new Vector3(__instance.GetMaxHealth(), over, __instance.GetCenterPoint().y - foot.y));
            }
            catch (Exception e) { Fail("Herolde (Tod)", e); }
        }

        static void SendSkald(Player to, int flags, ZDOID id, Vector3 foot, Vector3 data)
        {
            if (ReferenceEquals(to, Player.m_localPlayer)) { OnSkald23B(0L, flags, id, foot, data); return; }
            ZDO zdo = zoneZdo != null ? zoneZdo(to) : null;
            EnsureRpc23B();
            if (zdo == null || ZRoutedRpc.instance == null) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), SkaldRpc, new object[] { flags, id, foot, data });
        }

        // Beim Spieler mit dem Herold. data: x max. Leben des Toten, y Ueberschuss, z Hoehe der Koerpermitte ueber dem Fuss.
        // Kommt lokal aus dem OnDeath-Prefix: hier nur Zustand setzen, Treffer laufen im naechsten Update (kein Damage im Damage).
        static void OnSkald23B(long sender, int flags, ZDOID id, Vector3 foot, Vector3 data)
        {
            Player me = Player.m_localPlayer;
            if (me == null || me.IsDead() || skaldMask == 0) return;
            try
            {
                float maxHp = data.x, over = data.y;
                Vector3 at = foot + Vector3.up * Mathf.Clamp(data.z, 0f, 10f);
                if ((flags & 1) != 0 && (skaldMask & 1) != 0)
                {
                    // ein Kill durch einen Blitz des laufenden Sturms verlaengert ihn nicht (sonst traegt er sich selbst)
                    float t;
                    if (!(G23BRt.boltAt.TryGetValue(id, out t) && Time.time - t < 1f)) StormStart(me);
                }
                if ((flags & 2) != 0 && (skaldMask & 2) != 0) gems22Pending.Add(delegate { RimeShatter(me, foot, at, maxHp); });
                if (over > 0f && (flags & 4) == 0 && (skaldMask & 4) != 0) gems22Pending.Add(delegate { AshBurn(me, foot, at, over); });
            }
            catch (Exception e) { Fail("Herolde (Kill)", e); }
        }

        // ---------------------------------------------------------------- Thunder Skald: 3 s Blitze

        static void StormStart(Player me)
        {
            if (mWeaponBase == null || mDeal == null) return;
            if (G23BRt.storm != null) StormEnd("neu ausgeloest");
            var d = new HitData.DamageTypes();
            d.m_lightning = Mathf.Max(0f, Convert.ToSingle(mWeaponBase.Invoke(null, new object[] { me, me.GetCurrentWeapon() })) * skaldShare[0]);
            var s = new StormState { Until = Time.time + StormTime, Next = Time.time + 0.15f, Gap = StormGap(StormTime - 0.3f, skaldTargets), Radius = skaldRadius[0],
                                     Left = skaldTargets, Rank = skaldRank[0], D = d, Node = skaldNode[0] };
            G23BRt.storm = s;
            log.LogInfo("[Gem-Diag] Thunder Skald L" + s.Rank + ": Weg Tod eines geschockten Gegners, " + StormTime.ToString("0", Inv) + " s Blitze in bis zu " + s.Left +
                        " Gegner im Umkreis von " + s.Radius.ToString("0.#", Inv) + " m, je " + d.m_lightning.ToString("0.#", Inv) + " Blitz (" + Pct(skaldShare[0]) +
                        " des Waffen-Grundschadens), Kosten Reserve");
        }

        static void StormEnd(string why)
        {
            StormState s = G23BRt.storm;
            G23BRt.storm = null;
            if (s != null) GemDiag("Thunder Skald", s.Rank, "Blitze nach dem Tod eines geschockten Gegners (" + why + ")", s.Hits, s.Dealt, "Kosten Reserve");
        }

        static void StormTick(Player me, float now)
        {
            StormState s = G23BRt.storm;
            if (me == null || me.IsDead() || now > s.Until || s.Left <= 0 || (skaldMask & 1) == 0) { StormEnd("Ende"); return; }
            if (now < s.Next) return;
            // jeder Blitz trifft einen Gegner, den dieser Sturm noch nicht getroffen hat; ohne Ziel wartet er
            Character best = null;
            float bestSq = float.MaxValue;
            Vector3 pos = me.transform.position;
            foreach (Character c in FoesNear(pos, s.Radius, me, null))
            {
                if (s.Struck.Contains(c)) continue;
                float sq = (c.transform.position - pos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            if (best == null) { s.Next = now + 0.2f; return; }
            s.Next = now + s.Gap;
            s.Left--;
            s.Struck.Add(best);
            if (G23BRt.boltAt.Count > 64) G23BRt.boltAt.Clear();
            G23BRt.boltAt[best.GetZDOID()] = now;
            Vector3 at = best.GetCenterPoint();
            if (mBoltShow != null) { try { mBoltShow.Invoke(null, new object[] { at + new Vector3(0.6f, 14f, 0.4f), at }); } catch (Exception) { } }
            Wave(CueStormBolt, at, 0.7f, false);
            inSkald23B = true;
            try { mDeal.Invoke(null, new object[] { best, me, s.D, at, s.Node, 0f, false }); }
            finally { inSkald23B = false; }
            s.Hits++; s.Dealt += s.D.m_lightning;
        }

        // ---------------------------------------------------------------- Rime Skald: Zerspringen

        // Fester Frosttreffer wie der Ausbruch von Skadi's Mark (kein Gem-Treffer mit Skalierung, sonst hielte der Deckel nicht).
        // Suche vom Fuss des Toten (wie 2.2.5).
        static void RimeShatter(Player me, Vector3 foot, Vector3 at, float maxHp)
        {
            if (me == null || me.IsDead() || (skaldMask & 2) == 0) return;
            float share = skaldShare[1], radius = skaldRadius[1];
            int hits = 0;
            float sum = 0f;
            foreach (Character c in FoesNear(foot, radius, me, null))
            {
                float dmg = RimeBurst(maxHp, share, c.GetMaxHealth(), c.IsBoss());
                if (!(dmg > 0f)) continue;
                var hit = new HitData();
                hit.m_damage.m_frost = dmg;
                hit.m_point = c.GetCenterPoint();
                Vector3 dir = c.transform.position - foot; dir.y = 0f;
                hit.m_dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                hit.m_attacker = me.GetZDOID();
                hit.m_skill = Skills.SkillType.None;
                hit.m_hitType = HitData.HitType.PlayerHit;
                // fester Treffer: weder die Herolde noch die Treffer-Wirkungen der Stufe A (Loki's Mark, Splintering Blow,
                // Thread-Cutter in Hit23Prefix) greifen zu, sonst hielte der Deckel nicht
                bool was = inCopy23;
                inSkald23B = true; inCopy23 = true;
                try { c.Damage(hit); }
                finally { inSkald23B = false; inCopy23 = was; }
                hits++; sum += dmg;
            }
            Wave(CueFrostWave, at, radius, true);
            Wave(CueSkaldShatter, at, 1f, false);
            log.LogInfo("[Gem-Diag] Rime Skald L" + skaldRank[1] + ": Weg Tod eines unterkuehlten oder gefrorenen Gegners (max. Leben " + maxHp.ToString("0", Inv) +
                        "), Treffer " + hits + ", Schaden " + sum.ToString("0.#", Inv) + " Frost (" + Pct(share) + " seines Lebens, Radius " + radius.ToString("0.#", Inv) +
                        " m, je Ziel hoechstens " + Pct(BurstCap) + " seines Lebens, Bosse die Haelfte), Kosten Reserve");
        }

        // ---------------------------------------------------------------- Ember Skald: Brennen aus dem Ueberschuss

        static void AshBurn(Player me, Vector3 foot, Vector3 at, float over)
        {
            if (me == null || me.IsDead() || (skaldMask & 4) == 0) return;
            float share = skaldShare[2], radius = skaldRadius[2], perSec = over * share, now = Time.time;
            if (!(perSec > 0f)) return;
            int lit = 0;
            foreach (Character c in FoesNear(foot, radius, me, null))
            {
                // je Gegner brennt nur der staerkste Brand
                AshState old = null;
                foreach (AshState b in G23BRt.burns) if (ReferenceEquals(b.C, c)) { old = b; break; }
                if (old != null && old.PerSec >= perSec && old.Until > now) continue;
                if (old != null) G23BRt.burns.Remove(old);
                G23BRt.burns.Add(new AshState { C = c, PerSec = perSec, Until = now + AshTime + 0.1f, Next = now + 1f });
                lit++;
            }
            Wave(CueSkaldCorpse, at, 1f, false);
            Wave(CueSkaldFire, foot, radius, true);
            log.LogInfo("[Gem-Diag] Ember Skald L" + skaldRank[2] + ": Weg Kill mit Ueberschuss " + over.ToString("0.#", Inv) + " (hoechstens das max. Leben des Toten), Treffer " +
                        lit + ", Schaden " + perSec.ToString("0.#", Inv) + " Feuer je Sekunde und Gegner (" + Pct(share) + " des Ueberschusses) fuer " +
                        AshTime.ToString("0", Inv) + " s, Radius " + radius.ToString("0.#", Inv) + " m, Kosten Reserve");
        }

        static void AshTick(Player me, float now)
        {
            for (int i = G23BRt.burns.Count - 1; i >= 0; i--)
            {
                AshState b = G23BRt.burns[i];
                if (me == null || me.IsDead() || b.C == null || b.C.IsDead() || now > b.Until) { G23BRt.burns.RemoveAt(i); continue; }
                if (now < b.Next) continue;
                b.Next += 1f;
                var d = new HitData.DamageTypes();
                d.m_fire = b.PerSec;
                // fester Anteil des Ueberschusses: ohne Knoten (kein Ernte-Faktor) und ohne Krit-Wurf
                noCrit23 = true;
                try { Periodic23(b.C, me, d, HitData.HitType.Burning, null); }
                finally { noCrit23 = false; }
                Wave(CueSkaldBladeFire, b.C.GetCenterPoint(), 0.5f, false);
                ashHits++; ashDealt += b.PerSec;
            }
            if (G23BRt.burns.Count > 0 || ashHits == 0) return;
            GemDiag("Ember Skald", skaldRank[2], "Brennen aus dem Ueberschuss (Ende)", ashHits, ashDealt, "Kosten Reserve");
            ashHits = 0; ashDealt = 0f;
        }

        // ---------------------------------------------------------------- Prefabs (ZNetScene.Awake, wie der Wolf von Fenrir's Pup)

        // PoV skaliert Treffer und Leben zahmer Kreaturen (EnemyDifficulty: Config "Tamed creature strength", Vorgabe 0,5, dazu die
        // Biom-Leiter). Golems und Wichte bekommen Schlag und Leben von GE; ueber PoVs API bleiben sie davon ausgenommen, sonst
        // waere der Schlag halb so stark wie im Tooltip.
        static bool leftAlone23B;
        static void LeaveAlone23B()
        {
            if (leftAlone23B) return;
            leftAlone23B = true;
            try
            {
                Type t = AccessTools.TypeByName("Valheiman.Api.Creatures");
                MethodInfo m = t != null ? AccessTools.Method(t, "LeaveAlone", new[] { typeof(string), typeof(string) }) : null;
                if (m == null || !m.IsStatic) { WarnOnce("leavealone23b", "PoV Api.Creatures.LeaveAlone fehlt: PoV skaliert Schlag und Leben der Golems und Wichte wie bei zahmen Kreaturen."); return; }
                for (int k = 0; k < MinionPrefabs.Length; k++) m.Invoke(null, new object[] { MinionPrefabs[k], "PoV Gem Extensions" });
            }
            catch (Exception e) { Fail("LeaveAlone (Golems, Wichte)", e); }
        }

        static void Scene23BPostfix(ZNetScene __instance)
        {
            if (__instance == null || mContentPrefab == null) return;
            LeaveAlone23B();
            for (int k = 0; k < MinionPrefabs.Length; k++)
            {
                if (k == KindWight ? !wightsOn23B : !golemsOn23B) continue;
                try
                {
                    GameObject have = __instance.GetPrefab(MinionPrefabs[k]);
                    if (have == null && G23BRt.prefabs[k] != null)
                    {
                        // der Klon lebt noch (DontDestroyOnLoad), die neue Szene kennt ihn nur noch nicht
                        mContentPrefab.Invoke(null, new object[] { G23BRt.prefabs[k] });
                        have = G23BRt.prefabs[k];
                    }
                    if (have != null) { G23BRt.prefabs[k] = have; continue; }
                    GameObject src = __instance.GetPrefab(k == KindWight ? "Bat" : "StoneGolem");
                    if (src == null) continue;
                    if (summonShelf == null)
                    {
                        summonShelf = new GameObject("Senf_SummonShelf");
                        summonShelf.SetActive(false);
                        UnityEngine.Object.DontDestroyOnLoad(summonShelf);
                    }
                    GameObject go = UnityEngine.Object.Instantiate(src, summonShelf.transform);
                    go.name = MinionPrefabs[k];
                    go.transform.localScale = src.transform.localScale * (k == KindWight ? WightScale : GolemScale);
                    MinionPrefabSetup(__instance, go, k);
                    mContentPrefab.Invoke(null, new object[] { go });
                    G23BRt.prefabs[k] = go;
                    log.LogInfo((k == KindWight ? WightName : GolemNames[k]) + ": Prefab " + MinionPrefabs[k] + " angelegt (Klon von " + src.name + ").");
                }
                catch (Exception e) { Fail("Prefab " + MinionPrefabs[k], e); }
            }
        }

        static void MinionPrefabSetup(ZNetScene scene, GameObject go, int k)
        {
            Character c = go.GetComponent<Character>();
            if (c != null)
            {
                c.m_faction = Character.Faction.PlayerSpawned;
                c.m_name = k == KindWight ? WightName : GolemNames[k];
                c.m_boss = false;
                c.m_group = ""; // nicht in der Gruppe des Originals: der Klon kaempft auch gegen wilde Golems bzw. Fledermaeuse
                c.m_defeatSetGlobalKey = ""; // der Tod eines Klons setzt keinen Weltschluessel
                // Todes-Effekte (Truemmer, Ragdoll) in der Groesse des Klons
                if (c.m_deathEffects != null && c.m_deathEffects.m_effectPrefabs != null)
                    foreach (EffectList.EffectData fx in c.m_deathEffects.m_effectPrefabs) if (fx != null) fx.m_inheritParentScale = true;
            }
            // keine Beute, nichts auf den Boden
            CharacterDrop drop = go.GetComponent<CharacterDrop>();
            if (drop != null) UnityEngine.Object.DestroyImmediate(drop);
            Procreation proc = go.GetComponent<Procreation>();
            if (proc != null) UnityEngine.Object.DestroyImmediate(proc);
            // nicht dauerhaft: nie im Weltstand, weg mit dem Halter (Abmelden, Absturz) und ausserhalb seines Bereichs, kein Besitzerwechsel
            ZNetView view = go.GetComponent<ZNetView>();
            if (view != null) view.m_persistent = false;
            MonsterAI ai = go.GetComponent<MonsterAI>();
            if (k == KindWight)
            {
                CharacterTimedDestruction ctd = go.GetComponent<CharacterTimedDestruction>() ?? go.AddComponent<CharacterTimedDestruction>();
                ctd.m_triggerOnAwake = false; // die Dauer setzt der Ruf (Trigger), wie bei PoVs Night Brood
                ctd.m_timeoutMin = ctd.m_timeoutMax = 60f;
                if (ai != null) ai.m_attackPlayerObjects = false;
                MinionTint(go, new Color(1f, 0.5f, 0.2f), new Color(1.6f, 0.55f, 0.1f), true);
                MinionGlow(go, new Color(1f, 0.5f, 0.15f), 3f, 1.3f, 0f);
                int flames = BorrowFlames(scene, go);
                if (flames == 0) log.LogInfo(WightName + ": keine Flammen vom Surtling uebernommen, die Wichte gluehen nur.");
            }
            else
            {
                if (ai != null)
                {
                    // der StoneGolem schlaeft als Felsen, bis ein Spieler nah ist: der Klon ist immer wach
                    ai.m_sleeping = false; ai.m_wakeupRange = 0f; ai.m_noiseWakeup = false; ai.m_fallAsleepDistance = 0f;
                    ai.m_wakeUpDelayMin = ai.m_wakeUpDelayMax = 0f;
                    ai.m_enableHuntPlayer = false; ai.m_attackPlayerObjects = false;
                    ai.m_fleeIfLowHealth = 0f; ai.m_fleeIfNotAlerted = false;
                    ai.m_avoidFire = false; ai.m_afraidOfFire = false;
                    ai.m_pathAgentType = Pathfinding.AgentType.Humanoid; // klein genug fuer die Wege des Spielers
                }
                GolemItems(go);
                if (k == 1) { MinionTint(go, new Color(1f, 0.55f, 0.4f), new Color(1.4f, 0.45f, 0.1f), false); MinionGlow(go, new Color(1f, 0.45f, 0.15f), 5f, 1.4f, 3f); }
                else if (k == 2) { MinionTint(go, new Color(0.62f, 0.86f, 1f), new Color(0.5f, 0.9f, 1.3f), false); MinionGlow(go, new Color(0.6f, 0.85f, 1f), 5f, 1.1f, 3f); }
                else if (k == 3) { MinionTint(go, new Color(0.95f, 0.95f, 0.7f), new Color(1.3f, 1.25f, 0.6f), false); MinionGlow(go, new Color(0.85f, 0.88f, 1f), 5f, 1.3f, 3f); }
            }
            if (tMarkComp != null && go.GetComponent(tMarkComp) == null) go.AddComponent(tMarkComp); // PoV: Minion (schont Gebaeude, Death-Song)
        }

        // Eigene Kopien der Angriffe des StoneGolem fuer den Klon (das Original bleibt). Gleicher Name wie das Original: Valheim
        // findet darueber Modell und Hash (ItemDrop.Awake, VisEquipment), die Werte kommen aus der Kopie (Humanoid.PickupPrefab nimmt
        // die Daten der Instanz). Schaden nur noch 1 Wucht als Platzhalter, ohne Holz- und Spitzhackenschaden: an Kreaturen setzt
        // Minion23BHitPrefix den Schlag ein, Baeume und Felsen bleiben stehen (nichts faellt auf den Boden). Reichweite, Hoehe und
        // Rueckstoss passend zum kleinen Klon.
        static void GolemItems(GameObject go)
        {
            Humanoid h = go.GetComponent<Humanoid>();
            if (h == null || summonShelf == null) return;
            h.m_defaultItems = GolemItemSet(h.m_defaultItems);
            h.m_randomWeapon = GolemItemSet(h.m_randomWeapon);
            h.m_randomArmor = GolemItemSet(h.m_randomArmor);
            h.m_randomShield = GolemItemSet(h.m_randomShield);
            if (h.m_randomSets != null) foreach (Humanoid.ItemSet set in h.m_randomSets) if (set != null) set.m_items = GolemItemSet(set.m_items);
            if (h.m_randomItems != null) foreach (Humanoid.RandomItem ri in h.m_randomItems) if (ri != null) ri.m_prefab = GolemItem(ri.m_prefab);
        }

        static GameObject[] GolemItemSet(GameObject[] src)
        {
            if (src == null) return null;
            var own = new GameObject[src.Length];
            for (int i = 0; i < src.Length; i++) own[i] = GolemItem(src[i]);
            return own;
        }

        static GameObject GolemItem(GameObject src)
        {
            if (src == null) return null;
            try
            {
                ItemDrop drop = src.GetComponent<ItemDrop>();
                if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null) return src;
                GameObject own;
                if (G23BRt.items.TryGetValue(src.name, out own) && own != null) return own;
                own = UnityEngine.Object.Instantiate(src, summonShelf.transform);
                own.name = src.name;
                ItemDrop.ItemData.SharedData s = own.GetComponent<ItemDrop>().m_itemData.m_shared;
                var placeholder = new HitData.DamageTypes();
                placeholder.m_blunt = 1f;
                s.m_damages = placeholder;
                s.m_damagesPerLevel = new HitData.DamageTypes();
                s.m_attackForce *= GolemReach;
                s.m_aiAttackRange *= GolemReach;
                s.m_aiAttackRangeMin *= GolemReach;
                GolemReachOf(s.m_attack);
                GolemReachOf(s.m_secondaryAttack);
                G23BRt.items[src.name] = own;
                return own;
            }
            catch (Exception e) { Fail("Angriff des Golems (" + src.name + ")", e); return src; }
        }

        static void GolemReachOf(Attack a)
        {
            if (a == null) return;
            a.m_attackRange *= GolemReach; a.m_attackHeight *= GolemReach; a.m_attackOffset *= GolemReach; a.m_attackRayWidth *= GolemReach;
            a.m_attackRayWidthCharExtra *= GolemReach; a.m_attackHeightChar1 *= GolemReach; a.m_attackHeightChar2 *= GolemReach;
        }

        // Eigene Materialien fuer den Klon (das Original bleibt): Grundfarbe mal tint; vorhandenes Leuchten wird umgefaerbt, mit force
        // leuchtet das ganze Modell (Wichte).
        static void MinionTint(GameObject go, Color tint, Color glow, bool force)
        {
            var made = new Dictionary<Material, Material>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.GetType().Name != "SkinnedMeshRenderer" && r.GetType().Name != "MeshRenderer") continue;
                Material[] mats = r.sharedMaterials;
                if (mats == null) continue;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i], own;
                    if (m == null) continue;
                    if (!made.TryGetValue(m, out own))
                    {
                        own = new Material(m);
                        if (own.HasProperty("_Color")) own.SetColor("_Color", own.GetColor("_Color") * tint);
                        if (own.HasProperty("_EmissionColor"))
                        {
                            Color old = own.GetColor("_EmissionColor");
                            float lit = Mathf.Max(old.r, Mathf.Max(old.g, old.b));
                            if (force) { own.EnableKeyword("_EMISSION"); own.SetColor("_EmissionColor", glow); }
                            else if (lit > 0.01f) own.SetColor("_EmissionColor", glow * lit);
                        }
                        made[m] = own;
                    }
                    mats[i] = own;
                }
                r.sharedMaterials = mats;
            }
        }

        static void MinionGlow(GameObject go, Color colour, float range, float intensity, float height)
        {
            var lamp = new GameObject("senf_glow");
            lamp.transform.SetParent(go.transform, false);
            lamp.transform.localPosition = new Vector3(0f, height, 0f);
            Light l = lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colour;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        // Flammen des Surtlings an den Wicht: ein reines Partikel-Objekt aus dessen Prefab (nur Transform und Partikel, nichts mit Logik).
        // Der Typ ParticleSystem liegt in einem Unity-Modul, gegen das GE nicht baut: ueber Reflexion.
        static int BorrowFlames(ZNetScene scene, GameObject host)
        {
            try
            {
                GameObject donor = scene.GetPrefab("Surtling");
                Type tPs = Type.GetType("UnityEngine.ParticleSystem, UnityEngine.ParticleSystemModule");
                if (donor == null || tPs == null) return 0;
                foreach (Component ps in donor.GetComponentsInChildren(tPs, true))
                {
                    if (ps == null) continue;
                    bool plain = true;
                    foreach (Component x in ps.gameObject.GetComponentsInChildren<Component>(true))
                        if (x != null && !(x is Transform) && !x.GetType().FullName.StartsWith("UnityEngine.ParticleSystem", StringComparison.Ordinal)) { plain = false; break; }
                    if (!plain) continue;
                    GameObject flame = UnityEngine.Object.Instantiate(ps.gameObject, host.transform);
                    flame.name = "senf_flame";
                    flame.transform.localPosition = Vector3.zero;
                    flame.transform.localRotation = Quaternion.identity;
                    flame.transform.localScale = Vector3.one * 0.5f;
                    return 1;
                }
            }
            catch (Exception e) { Fail("Flammen der Wichte", e); }
            return 0;
        }

        // ---------------------------------------------------------------- Golems (aus RunOwn)

        static void SummonGolem(object e, object ev, Player me, object def, object mods, int rank, object gi, int kind)
        {
            string name = GolemNames[kind], id = GolemIds[kind];
            GameObject prefab = G23BRt.prefabs[kind];
            if (prefab == null) { PupNote("b23-prefab-" + kind, name + ": Golem-Prefab fehlt (StoneGolem in ZNetScene), der Effekt ruft nichts."); return; }
            float value = Mathf.Max(0f, FxNow(def, kind == 0 ? "regen" : kind == 1 ? "damage" : kind == 2 ? "crit" : "speed", rank, mods, e, null));
            GolemState same = null;
            foreach (GolemState g in G23BRt.golems) if (g.Kind == kind && !g.Died && g.C != null && !g.C.IsDead()) same = g;
            int alive = 0;
            foreach (GolemState g in G23BRt.golems) if (!g.Died && g.C != null && !g.C.IsDead()) alive++;
            int room = GolemRoom(alive, same != null, GolemMax);
            if (room == 1)
            {
                // lebt schon: Buff auf den Stand des Gems bringen (Rang, Level, Supports)
                if (same.Value != value || same.Rank != rank) { same.Value = value; same.Rank = rank; same.Payload = GolemPayload(kind, value); }
                PupNote("b23-alive-" + kind, name + ": der Golem lebt schon, kein neuer Ruf.");
                return;
            }
            if (room == 2) { PupNote("b23-limit-" + kind, name + ": es leben schon " + GolemMax + " Golems, kein neuer Ruf."); return; }
            string key = giIid(gi) ?? defId(def);
            float ready;
            if (ownReady.TryGetValue(key, out ready) && Time.time < ready)
            { PupNote("b23-rest-" + kind, name + ": ruht nach dem Tod des Golems noch " + (ready - Time.time).ToString("0", Inv) + " s, kein neuer Ruf."); return; }
            if (mWeaponBase == null) { PupNote("b23-base-" + kind, name + ": PoV GemRuntime.WeaponBase fehlt, der Effekt ruft nichts."); return; }
            // erst rechnen, dann rufen: eine Ausnahme liesse sonst einen herrenlosen Klon zurueck
            float strike = Mathf.Max(0f, WeaponBase(me, ev) * FxNow(def, "bite", rank, mods, e, null));
            float share = Mathf.Max(0.1f, FxNow(def, "health", rank, mods, e, null)), life = Mathf.Max(1f, me.GetMaxHealth() * share);
            float rest = P(def, "cooldown") * Mathf.Max(1f, More(fCooldownMore, mods));
            string payload = GolemPayload(kind, value);
            Vector3 at = me.transform.position + Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 2f + Vector3.up * 0.5f;
            GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
            Character c = go.GetComponent<Character>();
            if (c == null) { UnityEngine.Object.Destroy(go); PupNote("b23-char-" + kind, name + ": Prefab ohne Character, Golem verworfen."); return; }
            MonsterAI ai = go.GetComponent<MonsterAI>();
            try
            {
                ZDO zdo = zoneZdo != null ? zoneZdo(c) : null;
                if (zdo != null)
                {
                    zdo.Set(MinionHitKey, strike);
                    zdo.Set(PupOwnerKey, me.GetPlayerID()); // Halter: Death-Song zaehlt den Tod
                }
                c.SetTamed(true);
                if (mDiffEnsure != null && mDiffScaled != null)
                {
                    mDiffEnsure.Invoke(null, new object[] { c });
                    mDiffScaled.Invoke(null, new object[] { c, life });
                }
                else c.SetMaxHealth(life);
                c.SetHealth(c.GetMaxHealth());
                if (ai != null)
                {
                    ai.MakeTame();
                    ai.SetFollowTarget(me.gameObject);
                }
            }
            catch (Exception) { Dismiss23B(c); throw; } // kein halb eingerichteter Klon bleibt stehen (RunOwn meldet den Fehler)
            var state = new GolemState
            {
                C = c, Ai = ai, Kind = kind, Rank = rank, Id = id, Name = name, Key = key, Def = def, Value = value, Payload = payload,
                Cooldown = rest, Born = Time.time, Life = c.GetMaxHealth(), Strike = strike
            };
            G23BRt.golems.Add(state);
            minionBeat = 0f; // Buff sofort
            Wave(CueMinionCall, at, 1f, false);
            log.LogInfo("[Gem-Diag] " + name + " L" + rank + ": Weg Zauber ueber Trigger, Golem gerufen (Leben " + state.Life.ToString("0", Inv) + " = " + Pct(share) +
                        " deines Lebens, Schlag " + strike.ToString("0.#", Inv) + " " + MinionTypes[kind] + "), Buff " + GolemBuffText(kind, value) +
                        (kind > 0 && state.Payload == null ? " (PoV-Stat fehlt, wirkt nicht)" : "") + ", Treffer 0, Schaden 0, " + EffectCost(e));
        }

        static string GolemBuffText(int kind, float v)
        {
            string p = (v * 100f).ToString("0.##", Inv) + " %";
            return kind == 0 ? "Regeneration " + p + " des max. Lebens je Sekunde fuer dich und den Golem" : kind == 1 ? p + " mehr Schaden"
                 : kind == 2 ? p + " mehr Krit-Chance" : p + " mehr Angriffs- und Zaubertempo";
        }

        // Buff als PoV-Mods mit Form "more" (Mod(stat, wert, more: true)): PoV rechnet Schaden, Krit-Chance und Tempo ueber StatSet.MulOf
        static string GolemPayload(int kind, float v)
        {
            if (kind == 0 || mEncode == null || cMod == null || tMod == null || !(v > 0f)) return null;
            try
            {
                object[] stats = kind == 1 ? new[] { statDamage } : kind == 2 ? new[] { statCrit23B } : new[] { statAttackSpeed, statCast23B };
                foreach (object s in stats) if (s == null) return null;
                Array m = Array.CreateInstance(tMod, stats.Length);
                for (int i = 0; i < stats.Length; i++) m.SetValue(cMod.Invoke(new object[] { stats[i], v, true }), i);
                return (string)mEncode.Invoke(null, new object[] { m });
            }
            catch (Exception e) { Fail("Golem-Buff", e); return null; }
        }

        // Arbeitet ein Gem mit dieser Id noch auf dem Board? Ohne lesbares Board "ja" (nichts entscheiden).
        static bool GemWorks23B(string id)
        {
            if (mSchemeGet == null || fSchemeNodes == null || fNodeState == null) return true;
            try
            {
                object scheme = mSchemeGet.Invoke(null, null);
                var nodes = scheme != null ? fSchemeNodes.GetValue(scheme) as IDictionary : null;
                if (nodes == null) return true;
                foreach (object n in nodes.Values)
                {
                    object gi = n != null ? nodeGem(n) : null;
                    object def = gi != null ? giDef(gi) : null;
                    if (def != null && defId(def) == id && Convert.ToInt32(fNodeState.GetValue(n)) == StateWorking) return true;
                }
                return false;
            }
            catch (Exception) { return true; }
        }

        // Wegschicken ohne Tod: keine Ruhezeit, kein Death-Song
        static void Dismiss23B(Character c)
        {
            if (c == null || ZNetScene.instance == null) return;
            try
            {
                ZNetView v = c.GetComponent<ZNetView>();
                if (v != null && v.IsValid() && !v.IsOwner()) v.ClaimOwnership();
                ZNetScene.instance.Destroy(c.gameObject);
            }
            catch (Exception e) { Fail("Minion wegschicken", e); }
        }

        static void GolemEnd(GolemState g, string why, bool died)
        {
            if (died) ownReady[g.Key] = Time.time + g.Cooldown;
            if (mStatusHide23B != null) { try { mStatusHide23B.Invoke(null, new object[] { "GemEffect.own." + g.Id }); } catch (Exception) { } }
            MinionHitsFlush(g.Kind);
            GemDiag(g.Name, g.Rank, "Golem " + why + " nach " + (Time.time - g.Born).ToString("0", Inv) + " s", 0, 0f,
                    "Buff " + GolemBuffText(g.Kind, g.Value) + " endet" + (g.Kind == 0 ? ", geheilt " + g.Healed.ToString("0.#", Inv) : "") +
                    (died ? ", neuer Ruf in " + g.Cooldown.ToString("0.#", Inv) + " s" : ", neuer Ruf sofort"));
        }

        // Jede Sekunde: Ende erkennen, Golem beim Halter halten, Buff auffrischen
        static void GolemBeat(Player me, float now)
        {
            for (int i = G23BRt.golems.Count - 1; i >= 0; i--)
            {
                GolemState g = G23BRt.golems[i];
                bool gone = g.C == null; // von Unity zerstoert: gestorben (Died aus dem OnDeath-Prefix) oder aus dem Bereich gefallen
                if (g.Died || gone || g.C.IsDead())
                {
                    bool died = g.Died || !gone;
                    G23BRt.golems.RemoveAt(i);
                    GolemEnd(g, died ? "gestorben" : "verloren (ausserhalb deines Bereichs)", died);
                    continue;
                }
                if (!Tier23On(g.Id))
                {
                    G23BRt.golems.RemoveAt(i);
                    Dismiss23B(g.C);
                    GolemEnd(g, "weggeschickt (Stufe B ist abgeschaltet)", false);
                    continue;
                }
                if (me.IsDead()) continue;
                if (GemWorks23B(g.Id)) g.Off = 0f;
                else if (g.Off <= 0f) g.Off = now;
                else if (now - g.Off > GolemOffGrace)
                {
                    G23BRt.golems.RemoveAt(i);
                    Dismiss23B(g.C);
                    GolemEnd(g, "weggeschickt (sein Gem arbeitet nicht mehr auf dem Board)", false);
                    continue;
                }
                // nach dem Tod des Spielers folgt er dem neuen Koerper; haengt er fest, kommt er zurueck (wie PoVs Companions.Recall)
                if (g.Ai != null && g.Ai.GetFollowTarget() == null) g.Ai.SetFollowTarget(me.gameObject);
                if ((g.C.transform.position - me.transform.position).sqrMagnitude > GolemRecall * GolemRecall) GolemRecallNow(g, me);
                if (g.Kind == 0)
                {
                    float mine = me.GetMaxHealth() * g.Value, his = g.C.GetMaxHealth() * g.Value;
                    if (me.GetHealth() < me.GetMaxHealth()) { me.Heal(mine, false); g.Healed += mine; }
                    if (g.C.GetHealth() < g.C.GetMaxHealth()) g.C.Heal(his, false);
                }
                else if (g.Payload != null && mReceived != null) mReceived.Invoke(null, new object[] { me.GetPlayerID(), g.Id, g.Payload, GolemHold });
                GolemStatus(g);
            }
        }

        static void GolemRecallNow(GolemState g, Player me)
        {
            ZNetView v = g.C.GetComponent<ZNetView>();
            if (v == null || !v.IsValid() || !v.IsOwner()) return;
            Vector3 spot = me.transform.position - me.transform.forward * 2f + Vector3.up * 0.5f;
            g.C.transform.position = spot;
            Rigidbody body = g.C.GetComponent<Rigidbody>();
            if (body != null) { body.position = spot; body.linearVelocity = Vector3.zero; }
            Wave(CueMinionCall, spot, 0.7f, false);
            log.LogInfo("[Gem-Diag] " + g.Name + " L" + g.Rank + ": Weg Golem weiter als " + GolemRecall.ToString("0", Inv) + " m entfernt, zum Halter zurueckgeholt, Treffer 0, Schaden 0, Kosten -");
        }

        // Status-Symbol ueber PoVs TimedStatus.Show (mit dem Gem-Icon), jede Sekunde aufgefrischt
        static void GolemStatus(GolemState g)
        {
            if (mStatusShow == null) return;
            try
            {
                string icon = mStatusKey != null ? mStatusKey.Invoke(null, new[] { g.Def }) as string : null;
                mStatusShow.Invoke(null, PadArgs(mStatusShow, new object[] { "GemEffect.own." + g.Id, g.Name, g.Name + ": " + GolemTips[g.Kind], icon, GolemHold, false, null, false, false, null }));
            }
            catch (Exception) { }
        }

        // ---------------------------------------------------------------- Ember Wights (aus RunOwn)

        static void SummonWights(object e, object ev, Player me, object def, object mods, int rank)
        {
            GameObject prefab = G23BRt.prefabs[KindWight];
            if (prefab == null) { PupNote("b23-prefab-4", "Ember Wights: Prefab fehlt (Bat in ZNetScene), der Effekt ruft nichts."); return; }
            if (mWeaponBase == null) { PupNote("b23-base-4", "Ember Wights: PoV GemRuntime.WeaponBase fehlt, der Effekt ruft nichts."); return; }
            G23BRt.wights.RemoveAll(delegate(Character w) { return w == null || w.IsDead(); });
            int limit = Mathf.Clamp(Mathf.RoundToInt(P(def, "limit")), 1, 20), count = Mathf.Min(limit, Mathf.Clamp(Mathf.RoundToInt(P(def, "count")), 1, 10));
            float seconds = Mathf.Clamp(P(def, "duration"), 1f, 60f);
            float bite = Mathf.Max(0f, WeaponBase(me, ev) * FxNow(def, "bite", rank, mods, e, null)), life = MinionHealthFactor();
            // ueber dem Limit gehen die aeltesten (weggeschickt wie bei PoVs Night Brood, kein Tod)
            int sent = 0;
            while (G23BRt.wights.Count + count > limit && G23BRt.wights.Count > 0)
            {
                Dismiss23B(G23BRt.wights[0]);
                G23BRt.wights.RemoveAt(0);
                sent++;
            }
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = me.transform.position + Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * 1.5f + Vector3.up * 1.8f;
                GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
                Character c = go.GetComponent<Character>();
                if (c == null) { UnityEngine.Object.Destroy(go); continue; }
                try
                {
                    ZDO zdo = zoneZdo != null ? zoneZdo(c) : null;
                    if (zdo != null)
                    {
                        zdo.Set(MinionHitKey, bite);
                        zdo.Set(PupOwnerKey, me.GetPlayerID()); // Halter: Death-Song zaehlt den Tod
                    }
                    c.SetTamed(true);
                    if (mDiffEnsure != null && mDiffScaled != null)
                    {
                        mDiffEnsure.Invoke(null, new object[] { c });
                        mDiffScaled.Invoke(null, new object[] { c, Mathf.Max(0.1f, c.GetMaxHealth() * life) });
                    }
                    else c.SetMaxHealth(Mathf.Max(0.1f, c.GetMaxHealth() * life));
                    c.SetHealth(c.GetMaxHealth());
                    MonsterAI ai = go.GetComponent<MonsterAI>();
                    if (ai != null)
                    {
                        ai.MakeTame();
                        ai.SetFollowTarget(me.gameObject);
                    }
                    // ohne Zeitablauf kein Wicht: fehlt die Komponente, geht er sofort wieder
                    CharacterTimedDestruction ctd = go.GetComponent<CharacterTimedDestruction>();
                    if (ctd == null) { Dismiss23B(c); continue; }
                    ctd.Trigger(seconds);
                }
                catch (Exception) { Dismiss23B(c); throw; } // kein halb eingerichteter Klon bleibt stehen (RunOwn meldet den Fehler)
                G23BRt.wights.Add(c);
                Wave(CueSkaldFire, at, 0.6f, false);
                made++;
            }
            Wave(CueMinionCall, me.GetCenterPoint(), 0.8f, false);
            log.LogInfo("[Gem-Diag] Ember Wights L" + rank + ": Weg Zauber ueber Trigger, " + made + " Wichte gerufen (jetzt " + G23BRt.wights.Count + " von hoechstens " + limit +
                        (sent > 0 ? ", " + sent + " aelteste weggeschickt" : "") + ", " + seconds.ToString("0.#", Inv) + " s), Biss " + bite.ToString("0.#", Inv) +
                        " Feuer und Geist, Treffer 0, Schaden 0, " + EffectCost(e));
        }

        // ---------------------------------------------------------------- Schlag und Biss beim Besitzer des Ziels

        // Character.RPC_Damage (Prefix, vor allen anderen): der Treffer eines Golems oder Wichts bekommt Betrag und Art aus dem ZDO
        static void Minion23BHitPrefix(Character __instance, HitData hit)
        {
            if (__instance == null || hit == null || zoneZdo == null) return;
            try
            {
                Character a = hit.GetAttacker();
                int kind = a != null ? MinionKindOf(a.gameObject.name) : -1;
                if (kind < 0) return;
                ZDO zdo = zoneZdo(a);
                float amount = zdo != null ? zdo.GetFloat(MinionHitKey, 0f) : 0f;
                if (!(amount > 0f)) return;
                hit.m_damage = MinionStrike(kind, amount);
                Player me = Player.m_localPlayer;
                if (me == null || zdo.GetLong(PupOwnerKey, 0L) != me.GetPlayerID()) return;
                // Diagnose beim Halter: gesammelt, nicht je Schlag
                minionHits[kind]++; minionDealt[kind] += amount;
                if (minionHitsAt[kind] <= 0f) minionHitsAt[kind] = Time.time + MinionHitsEvery;
            }
            catch (Exception e) { Fail("Schlag der Golems und Wichte", e); }
        }

        static void MinionHitsFlush(int kind)
        {
            if (minionHits[kind] == 0) { minionHitsAt[kind] = 0f; return; }
            log.LogInfo("[Gem-Diag] " + (kind == KindWight ? "Ember Wights" : GolemNames[kind]) + ": Weg " + (kind == KindWight ? "Bisse der Wichte" : "Schlaege des Golems") +
                        " (gesammelt ueber bis zu " + MinionHitsEvery.ToString("0", Inv) + " s), Treffer " + minionHits[kind] + ", Schaden " +
                        minionDealt[kind].ToString("0.#", Inv) + " " + MinionTypes[kind] + " vor Ruestung, Kosten - (Minion)");
            minionHits[kind] = 0; minionDealt[kind] = 0f; minionHitsAt[kind] = 0f;
        }

        // ---------------------------------------------------------------- Update (aus Gems23Tick)

        static void Gems23BTick()
        {
            try
            {
                EnsureRpc23B();
                if (!ReferenceEquals(ZNet.instance, G23BRt.net))
                {
                    // neue Welt: alte Kreaturen und Zustaende gibt es nicht mehr
                    G23BRt.net = ZNet.instance;
                    G23BRt.Clear();
                    skaldMaskSent = -1;
                }
                Player me = Player.m_localPlayer;
                float now = Time.time;
                int mask = 0;
                for (int k = 0; k < 3; k++) if (now - skaldSeen[k] <= SkaldHold && Tier23On(SkaldIds[k])) mask |= 1 << k;
                skaldMask = mask;
                if (me != null && zoneZdo != null && (mask != skaldMaskSent || !ReferenceEquals(me, G23BRt.maskFor)))
                {
                    // der Besitzer eines Gegners meldet Kills nur Spielern, deren ZDO einen Herold nennt
                    ZDO zdo = zoneZdo(me);
                    if (zdo != null) { zdo.Set(SkaldMaskKey, mask); skaldMaskSent = mask; G23BRt.maskFor = me; }
                }
                if (G23BRt.storm != null) StormTick(me, now);
                if (G23BRt.burns.Count > 0 || ashHits > 0) AshTick(me, now);
                if (now < minionBeat) return;
                minionBeat = now + 1f;
                ashNear = false;
                if (zoneZdo != null)
                    foreach (Player p in Player.GetAllPlayers())
                    {
                        ZDO zdo = p != null ? zoneZdo(p) : null;
                        if (zdo != null && (zdo.GetInt(SkaldMaskKey, 0) & 4) != 0) { ashNear = true; break; }
                    }
                if (me == null) return;
                if (G23BRt.golems.Count > 0) GolemBeat(me, now);
                if (G23BRt.wights.Count > 0) G23BRt.wights.RemoveAll(delegate(Character w) { return w == null || w.IsDead(); });
                for (int k = 0; k < minionHits.Length; k++)
                    if (minionHitsAt[k] > 0f && (now >= minionHitsAt[k] || (k == KindWight && G23BRt.wights.Count == 0))) MinionHitsFlush(k);
            }
            catch (Exception e) { Fail("Skill-Gems 2.3 Stufe B Update", e); }
        }
    }
}
