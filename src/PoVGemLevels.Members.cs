// PoV Gem Extensions 2.3.5 (Auftrag Hauptchat 07.12.2026): PoV 7.3.0 macht GemDef.Tags vom Feld zur Property
// (get_Tags = GemTagRows.Of(OwnTags), set_Tags schreibt OwnTags). GE 2.3.4 suchte ein Feld, bekam null und legte deshalb unter
// 7.3.0 keinen der 15 Trigger-Gems an (PoV verwirft sie beim Laden vom Board: Verlust fuer Spieler); dazu passten Splintering
// Blow, Twin Ravens, Thread-Cutter und Starkad's Fury an nichts, und die Spell-Umwandlung blieb aus.
//
// Abhilfe fuer diese und jede kuenftige Stelle derselben Art: alle Feld-Suchen laufen ueber PovField. Gibt es das Feld, kommt
// genau das FieldInfo zurueck wie bisher (unter 7.2.1 aendert sich nichts). Gibt es stattdessen eine Property gleichen Namens,
// kommt ein PropField zurueck: ein FieldInfo, das Lesen und Schreiben an Getter und Setter weiterreicht. Die vorhandenen
// Lesestellen (GetValue, SetValue, FieldType) bleiben damit unveraendert. Die schnellen Zugriffe (Getter<T>, Setter<T>, ZdoGetter)
// rufen bei einem PropField die Methode statt ldfld/stfld.
// Welche Namen als Property gebunden wurden, steht beim Start im Log ("Als Property gelesen: ...").
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;

namespace Senfdeckel.PoVGemLevels
{
    // Ein FieldInfo ueber einer Property. Nur fuer Reflection-Zugriffe (GetValue/SetValue); FieldHandle gibt es nicht.
    internal sealed class PropField : FieldInfo
    {
        readonly PropertyInfo prop;
        readonly MethodInfo getter, setter;

        public PropField(PropertyInfo p)
        {
            prop = p;
            getter = p.GetGetMethod(true);
            setter = p.GetSetMethod(true);
        }

        public PropertyInfo Property { get { return prop; } }
        public MethodInfo Getter { get { return getter; } }
        public MethodInfo Setter { get { return setter; } }

        public override FieldAttributes Attributes
        {
            get
            {
                FieldAttributes a = FieldAttributes.Public;
                if (getter != null && getter.IsStatic) a |= FieldAttributes.Static;
                if (setter == null) a |= FieldAttributes.InitOnly;
                return a;
            }
        }
        public override RuntimeFieldHandle FieldHandle { get { throw new NotSupportedException("Property " + prop.DeclaringType.Name + "." + prop.Name + " hat kein Feld."); } }
        public override Type FieldType { get { return prop.PropertyType; } }
        public override Type DeclaringType { get { return prop.DeclaringType; } }
        public override Type ReflectedType { get { return prop.ReflectedType; } }
        public override string Name { get { return prop.Name; } }

        public override object GetValue(object obj)
        {
            try { return getter.Invoke(obj, null); }
            catch (TargetInvocationException e) { if (e.InnerException != null) throw e.InnerException; throw; }
        }

        public override void SetValue(object obj, object value, BindingFlags invokeAttr, Binder binder, CultureInfo culture)
        {
            if (setter == null) throw new FieldAccessException("Property " + prop.DeclaringType.Name + "." + prop.Name + " hat keinen Setter.");
            try { setter.Invoke(obj, new[] { value }); }
            catch (TargetInvocationException e) { if (e.InnerException != null) throw e.InnerException; throw; }
        }

        public override object[] GetCustomAttributes(bool inherit) { return prop.GetCustomAttributes(inherit); }
        public override object[] GetCustomAttributes(Type attributeType, bool inherit) { return prop.GetCustomAttributes(attributeType, inherit); }
        public override bool IsDefined(Type attributeType, bool inherit) { return prop.IsDefined(attributeType, inherit); }
        public override string ToString() { return prop.PropertyType + " " + prop.Name + " (Property)"; }
    }

    public partial class PoVGemLevelsPlugin
    {
        const BindingFlags DeclaredAll = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance |
                                         BindingFlags.DeclaredOnly;
        // "Typ.Name" jeder Suche, die auf einer Property gelandet ist (Startmeldung, Tests)
        static readonly List<string> propBound = new List<string>();

        // Feld mit diesem Namen (auch geerbt, wie AccessTools.Field), sonst Property mit Getter, sonst null. Ohne HarmonyX-Warnung.
        internal static FieldInfo PovField(Type t, string name)
        {
            if (t == null || string.IsNullOrEmpty(name)) return null;
            for (Type c = t; c != null; c = c.BaseType)
            {
                FieldInfo f = c.GetField(name, DeclaredAll);
                if (f != null) return f;
            }
            for (Type c = t; c != null; c = c.BaseType)
            {
                PropertyInfo p;
                try { p = c.GetProperty(name, DeclaredAll); }
                catch (AmbiguousMatchException) { p = null; } // Indexer mit mehreren Formen
                if (p == null || p.GetIndexParameters().Length != 0 || p.GetGetMethod(true) == null) continue;
                string key = t.Name + "." + name;
                if (!propBound.Contains(key)) propBound.Add(key);
                return new PropField(p);
            }
            return null;
        }

        // ---------------------------------------------------------------- Selbstpruefung beim Start (2.3.5)

        static bool packAttempted;

        // Was von den eigenen Gems fehlt oder ohne Wirkung ist. Leer = alles da. Die Texte stehen so im Log.
        internal static List<string> SelfCheckProblems()
        {
            var bad = new List<string>();
            if (!packAttempted) return bad; // Paket per Config oder wegen fehlender Auren gar nicht angelegt: dafuer gibt es eigene Zeilen
            if (triggerByDef.Count < Triggers.Length)
                bad.Add("Trigger-Gems " + triggerByDef.Count + "/" + Triggers.Length + " angelegt" +
                        (triggerMissing != null ? " (in PoV fehlt: " + triggerMissing + ")" : ""));
            else if (triggersWorking < Triggers.Length)
                bad.Add("Trigger-Gems angelegt, aber ohne Wirkung (" + triggersWorking + "/" + Triggers.Length + " auf Energie)");
            if (effectByDef.Count < Effects.Length) bad.Add("Effekt-Gems " + effectByDef.Count + "/" + Effects.Length + " angelegt");
            if (curseByDef.Count < CurseSpecs.Length) bad.Add("Fluch-Gems " + curseByDef.Count + "/" + CurseSpecs.Length + " angelegt");
            if (techByDef.Count < Techs.Length) bad.Add("Angriffs-Gems " + techByDef.Count + "/" + Techs.Length + " angelegt");
            if (fDefTags == null)
                bad.Add("GemDef.Tags nicht lesbar: Splintering Blow, Twin Ravens, Thread-Cutter und Starkad's Fury passen an keinen Gem");
            if (mSpellBase == null) bad.Add("Spell-Umwandlung aus: Zauber-Gems ohne passende Waffen-Art machen keinen Waffenschaden");
            if (registerFailed.Count > 0) bad.Add("nicht im PoV-Katalog: " + string.Join(", ", registerFailed.ToArray()));
            return bad;
        }

        static void SelfCheck()
        {
            List<string> bad;
            try { bad = SelfCheckProblems(); }
            catch (Exception e) { log.LogError("Selbstpruefung der Gems nicht moeglich: " + e.GetType().Name + ": " + e.Message); return; }
            string props = propBound.Count > 0 ? " Als Property gelesen: " + string.Join(", ", propBound.ToArray()) + "." : "";
            if (bad.Count == 0)
            {
                log.LogInfo("Selbstpruefung: Trigger " + triggerByDef.Count + "/" + Triggers.Length + ", Effekte " + effectByDef.Count + "/" +
                            Effects.Length + ", Flueche " + curseByDef.Count + "/" + CurseSpecs.Length + ", Angriffe " + techByDef.Count + "/" +
                            Techs.Length + ", GemDef.Tags als " + MemberKind(fDefTags) +
                            (packAttempted ? "" : " (Gem-Paket nicht angelegt)") + "." + props);
                return;
            }
            log.LogError("GEMS FEHLEN ODER WIRKEN NICHT (" + bad.Count + "): " + string.Join("; ", bad.ToArray()) +
                         ". PoV verwirft Gems ohne Eintrag beim Laden vom Board. Diesen Stand nicht mit echten Charakteren betreiben." + props);
        }

        // "Feld" oder "Property" fuer Meldungen; null bleibt "fehlt".
        internal static string MemberKind(FieldInfo f) { return f == null ? "fehlt" : f is PropField ? "Property" : "Feld"; }

        // Wert eines Felds oder einer Property auf den IL-Stapel (Objekt liegt schon oben, bei statischen nichts).
        static void EmitLoad(ILGenerator il, FieldInfo f)
        {
            var p = f as PropField;
            if (p == null) { il.Emit(f.IsStatic ? OpCodes.Ldsfld : OpCodes.Ldfld, f); return; }
            il.Emit(p.Getter.IsStatic || p.DeclaringType.IsValueType ? OpCodes.Call : OpCodes.Callvirt, p.Getter);
        }

        // Wert vom IL-Stapel in ein Feld oder eine Property (Objekt und Wert liegen oben).
        static void EmitStore(ILGenerator il, FieldInfo f)
        {
            var p = f as PropField;
            if (p == null) { il.Emit(f.IsStatic ? OpCodes.Stsfld : OpCodes.Stfld, f); return; }
            if (p.Setter == null) throw new FieldAccessException("Property " + p.DeclaringType.Name + "." + p.Name + " hat keinen Setter.");
            il.Emit(p.Setter.IsStatic || p.DeclaringType.IsValueType ? OpCodes.Call : OpCodes.Callvirt, p.Setter);
        }
    }
}
