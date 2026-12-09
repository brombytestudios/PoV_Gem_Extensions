// PoV Gem Extensions 2.4.1: neues Aussehen von Black Hole (Entscheidung des Nutzers 08.12.2026 "C: wie B, mit Lichtbeugung").
// Das Sicht-Modul Senfdeckel.BlackHoleLook kommt als Quelltext aus Tools\BlackHoleVorbau\src (fuenf Dateien, eine Quelle,
// keine Kopie; Build-PoVGemLevels.ps1 haengt sie an). Diese Datei ist nur die Anbindung an das Plugin: lokale Config, ein RPC,
// Senden, Vorwaermen je Szene. Spielwerte (Schaden, Wirkradius, Dauer, Kosten, Sog) stehen unveraendert in Gems22.cs.
//
// Ablauf: Der Wirkende sendet "Senf_HoleFx" (Ort, Wirkradius, Sekunden) an alle; ZRoutedRpc ruft den Empfaenger auch beim
// Absender selbst auf. Jeder Client zeichnet das Loch selbst (HoleLook.Open). Sekunden <= 0 heisst: das Loch dieses
// Absenders vorzeitig schliessen. Am regulaeren Ende wird nichts gesendet, das Bild endet von selbst.
// Rueckfall von selbst (im Modul): C (mit Lichtbeugung, braucht das eingebettete Shader-Buendel) -> B (ohne) -> aus.
// Auf dem Server ohne Grafik laeuft nichts davon: Hook meldet false, der RPC bleibt angemeldet und tut dort nichts.
using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using Senfdeckel.BlackHoleLook;
using UnityEngine;

namespace Senfdeckel.PoVGemLevels
{
    public partial class PoVGemLevelsPlugin
    {
        const string HoleRpc = "Senf_HoleFx";
        const string HoleSection = "13 - Black Hole";
        static ConfigEntry<bool> cfgHoleLens;
        static ConfigEntry<string> cfgHoleLensApis;
        static bool holeFxOn;                    // false: Server ohne Grafik oder Anbindung fehlgeschlagen
        internal static string holeFxState = "-";
        internal static int holeFxSent, holeFxSeen, holeFxErrors; // fuer den Autopiloten
        static ZRoutedRpc holeRpcOn;

        // Aus Awake. cfg darf null sein (Tests).
        static string InitHoleFx(ConfigFile cfg, Harmony harmony, System.Collections.Generic.List<string> failed)
        {
            bool lens = true;
            string apis = HoleLook.LensApis;
            try
            {
                if (cfg != null)
                {
                    cfgHoleLens = cfg.Bind(HoleSection, "Black Hole: Lichtbeugung", true,
                        "Black Hole mit Lichtbeugung zeichnen (das Bild biegt sich um den Kern). Aus: ohne Lichtbeugung. Nur lokal, nur das " +
                        "Aussehen; wirkt nach dem naechsten Start des Spiels. Faellt von selbst weg, wenn die Grafikkarte den Shader nicht kann.");
                    cfgHoleLensApis = cfg.Bind(HoleSection, "Black Hole: Grafik-Schnittstellen", HoleLook.LensApis,
                        "Fuer Tests. Grafik-Schnittstellen, auf denen die Lichtbeugung versucht wird, mit Semikolon getrennt. Leer: nie " +
                        "(wie ohne Shader-Buendel). Nur lokal; wirkt nach dem naechsten Start des Spiels.");
                    lens = cfgHoleLens.Value;
                    apis = cfgHoleLensApis.Value ?? "";
                }
                bool bundle = false;
                foreach (string n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                    if (n.EndsWith("senf_hole_look", StringComparison.Ordinal)) bundle = true;
                // Server ohne Grafik: Hook meldet false, nichts wird je gebaut. Der RPC wird trotzdem angemeldet (EnsureHoleRpc).
                holeFxOn = HoleLookValheim.Hook(delegate(string s) { HoleLog(s); });
                if (!holeFxOn) return holeFxState = "Black Hole Aussehen: aus (kein Grafikgeraet, Server); RPC " + HoleRpc + " ohne Wirkung";
                HoleLook.LensWanted = lens;
                HoleLook.LensApis = apis;
                MethodInfo mSceneAwake = AccessTools.Method(typeof(ZNetScene), "Awake");
                bool scene = false;
                if (mSceneAwake != null && harmony != null)
                    Try(failed, "ZNetScene.Awake (Black Hole vorwaermen)", delegate { harmony.Patch(mSceneAwake, null, Hm("HoleScenePostfix")); scene = true; });
                return holeFxState = "Black Hole Aussehen: neues Bild an (RPC " + HoleRpc + "), Lichtbeugung " + (lens ? "gewuenscht" : "per Config aus") +
                                     ", Schnittstellen '" + apis + "', Shader-Buendel " + (bundle ? "eingebettet" : "nicht eingebettet (ohne Lichtbeugung)") +
                                     ", Vorwaermen je Szene " + (scene ? "an" : "AUS");
            }
            catch (Exception e)
            {
                holeFxOn = false;
                holeFxErrors++;
                if (failed != null) failed.Add("Black Hole Aussehen: " + e.GetType().Name + ": " + e.Message);
                return holeFxState = "Black Hole Aussehen: AUS (Anbindung fehlgeschlagen), Black Hole wirkt ohne Bild";
            }
        }

        // Logzeilen des Sicht-Moduls (Wegwahl einmal je Start, Fehler-Stufen). Nie je Bild.
        static void HoleLog(string s)
        {
            try { if (log != null) log.LogInfo(s); }
            catch (Exception) { }
        }

        // Je ZRoutedRpc-Instanz einmal anmelden (aus Gems22Tick; auch wer nie sendet, muss empfangen)
        static void EnsureHoleRpc()
        {
            ZRoutedRpc r = ZRoutedRpc.instance;
            if (r == null || ReferenceEquals(r, holeRpcOn)) return;
            holeRpcOn = r;
            try { r.Register<Vector3, float, float>(HoleRpc, OnHoleFx); }
            catch (Exception e) { holeFxErrors++; Fail("Black Hole Aussehen (RPC)", e); }
        }

        // Empfang bei jedem Client, auch beim Absender. Das Modul klammert die Werte selbst (Radius 1 bis 60 m, Dauer 0,5 bis 10 s).
        static void OnHoleFx(long sender, Vector3 pos, float radius, float seconds)
        {
            if (!holeFxOn) return;
            holeFxSeen++;
            try
            {
                if (seconds <= 0f) HoleLook.Close(sender);
                else HoleLook.Open(sender, pos, radius, seconds);
            }
            catch (Exception e) { holeFxErrors++; Fail("Black Hole Aussehen", e); }
        }

        // Senden an alle. seconds <= 0: vorzeitig schliessen.
        internal static void HoleFxSend(Vector3 pos, float radius, float seconds)
        {
            try
            {
                EnsureHoleRpc();
                ZRoutedRpc r = ZRoutedRpc.instance;
                if (r == null) return;
                r.InvokeRoutedRPC(ZRoutedRpc.Everybody, HoleRpc, new object[] { pos, radius, seconds });
                holeFxSent++;
            }
            catch (Exception e) { holeFxErrors++; Fail("Black Hole Aussehen (Senden)", e); }
        }

        // Je Szene: Texturen, Materialien und ein Loch auf Vorrat, damit das erste Wirken nicht ruckt. Nicht auf dem Server.
        static void HoleScenePostfix()
        {
            if (!holeFxOn) return;
            try
            {
                if (ZNet.instance != null && ZNet.instance.IsDedicated()) return;
                HoleLook.Prewarm();
            }
            catch (Exception e) { holeFxErrors++; Fail("Black Hole Aussehen (Vorwaermen)", e); }
        }
    }
}
