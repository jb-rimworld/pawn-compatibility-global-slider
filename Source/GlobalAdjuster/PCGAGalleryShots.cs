// pcga.gallery: Workshop gallery pictures (v3 round, 07.12.2026). Test-only (JB_TESTS), explicit.
//   JB_UI_SHOTS=1 JBFramework/tools/jbmod PawnCompatibilityGlobalAdjuster test pcga.gallery <label> jomar.pawncompatibilityeditor
// Pictures: the base mod's editor with the global slider strip (before and after Apply), with Auto on, the add-on's settings window and a
// colonist's Social tab. The UI is pushed up by 110 px (Harmony postfix on UI.ApplyUIScale) so that the bottom bar sits above the caption
// strip of frame_shot.py. Nothing here ships.
#if JB_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using JBFramework.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PawnCompatibilityGlobalAdjuster.Tests
{
    static class GalPatch
    {
        public static int UiShift;
        static Harmony harmony;
        public static void On(int shift)
        {
            UiShift = shift;
            if (harmony != null) return;
            harmony = new Harmony("jb.pcga.gallery");
            harmony.Patch(AccessTools.Method(typeof(UI), "ApplyUIScale"), postfix: new HarmonyMethod(typeof(GalPatch), nameof(Post)));
            var rr = AccessTools.Method(typeof(ResourceReadout), "ResourceReadoutOnGUI");
            if (rr != null) harmony.Patch(rr, prefix: new HarmonyMethod(typeof(GalPatch), nameof(PreRes)));
        }
        public static void Off() { UiShift = 0; harmony?.UnpatchAll("jb.pcga.gallery"); harmony = null; }
        static bool PreRes() => UiShift == 0;      // the resource list of the test map is not part of the picture
        static void Post() { if (UiShift > 0) UI.screenHeight -= UiShift; }
    }

    sealed class PCGAGalleryShots : KitTestSuite
    {
        public override string Name => "pcga.gallery";
        public override bool ExplicitOnly => true;
        public override bool DrivenByFrames => true;
        public override int MaxFrames => 60000;

        string dir;

        public override IEnumerable<int> Run(TestContext t)
        {
            dir = Environment.GetEnvironmentVariable("JB_UI_SHOTS");
            t.Check(!string.IsNullOrEmpty(dir) && dir != "0", "JB_UI_SHOTS is set (" + dir + ")");
            if (string.IsNullOrEmpty(dir) || dir == "0") yield break;
            Directory.CreateDirectory(dir);
            var map = t.Map; var tm = Find.TickManager; tm.CurTimeSpeed = TimeSpeed.Paused;
            Prefs.DevMode = false;
            int mark = t.Mark();
            var comp = AutoAdjustState.Active; var g = GlobalAdjusterMod.Settings;
            t.Check(comp != null && BaseModAccess.Available, "the add-on and the base mod are there");
            if (comp == null || !BaseModAccess.Available) yield break;
            bool a0 = comp.autoEnabled; float t0 = comp.autoTarget; bool e0 = comp.exemptLoversAndFamily; var mode0 = g.mode;
            IDisposable scr = t.ScreenHeight(1080);
            var spawned = new List<Pawn>(); Window dlg = null;
            try
            {
                Daylight(map);
                foreach (var y in t.Frames(4)) yield return y;
                // six colonists who barely know each other
                var cols = GlobalAdjustment.GetColonists().ToList();
                while (cols.Count < 6) { var p = T.NewColonist(map); spawned.Add(p); cols.Add(p); }
                T.MakeStrangers(cols);
                var rnd = new System.Random(7);
                // varied, believable starting compatibility: write absolute values pair by pair through the add-on's own pipeline is not possible, so use the base store
                comp.autoEnabled = false; comp.autoTarget = 1.5f; comp.exemptLoversAndFamily = true; g.mode = AdjustMode.Relative;
                GalPatch.On(110);
                Hide(false); Quiet();
                var type = T.DialogType;
                t.Check(type != null, "the base mod's dialog type exists");
                if (type == null) yield break;

                // 1: the editor with the strip, slider on +1.50
                dlg = T.NoPause((Window)Activator.CreateInstance(type, true));
                Find.WindowStack.Add(dlg);
                foreach (var y in t.Frames(6)) yield return y;
                SetSlider(dlg, 1.5f);
                foreach (var y in t.Frames(6)) yield return y;
                t.Note("editor window " + dlg.windowRect);
                foreach (var y in Snap(t, "editor")) yield return y;
                // apply it
                int changed = GlobalAdjustment.Apply(AdjustMode.Relative, 1.5f, BaseModAccess.SliderMin, BaseModAccess.SliderMax);
                t.Note("Apply changed " + changed + " pairs");
                dlg.Close(false);
                foreach (var y in t.Frames(3)) yield return y;
                dlg = T.NoPause((Window)Activator.CreateInstance(type, true));
                Find.WindowStack.Add(dlg);
                foreach (var y in t.Frames(6)) yield return y;
                SetSlider(dlg, 1.5f);
                foreach (var y in t.Frames(6)) yield return y;
                foreach (var y in Snap(t, "editor_after")) yield return y;

                // 2: Auto on
                comp.autoEnabled = true; comp.autoTarget = 2.5f;
                foreach (var y in t.Frames(8)) yield return y;
                foreach (var y in Snap(t, "editor_auto")) yield return y;
                dlg.Close(false);
                comp.autoEnabled = false;
                foreach (var y in t.Frames(3)) yield return y;

                // 3: the add-on's settings window
                var mod = T.ModHandle;
                var sd = T.NoPause(new Dialog_ModSettings(mod));
                Find.WindowStack.Add(sd);
                foreach (var y in t.Frames(8)) yield return y;
                t.Note("settings window " + sd.windowRect);
                foreach (var y in Snap(t, "settings")) yield return y;
                sd.Close(false);
                foreach (var y in t.Frames(3)) yield return y;

                // 4: a colonist's Social tab
                Quiet();
                var who = cols[0];
                Find.Selector.ClearSelection(); Find.Selector.Select(who);
                Find.CameraDriver.SetRootPosAndSize(who.Position.ToVector3Shifted() + new Vector3(3.5f, 0f, 0f), 9f);
                Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect, false);
                foreach (var y in t.Frames(4)) yield return y;
                InspectPaneUtility.OpenTab(typeof(ITab_Pawn_Social));
                foreach (var y in t.Frames(10)) yield return y;
                foreach (var y in Snap(t, "social")) yield return y;
                Find.Selector.ClearSelection();
                Find.MainTabsRoot.EscapeCurrentTab(false);
            }
            finally
            {
                GalPatch.Off();
                Hide(false);
                foreach (var w in Find.WindowStack.Windows.ToList()) if (!(w is ImmediateWindow)) w.Close(false);
                foreach (var p in spawned) T.Dispose(p);
                T.ClearStore();
                comp.autoEnabled = a0; comp.autoTarget = t0; comp.exemptLoversAndFamily = e0; g.mode = mode0;
                scr.Dispose();
                tm.CurTimeSpeed = TimeSpeed.Ultrafast;
            }
            t.CheckNoRedErrors(mark, "no red errors while the gallery was photographed");
        }

        static void SetSlider(Window dlg, float v)
        {
            var f = AccessTools.Field(typeof(Patch_DialogGlobalSlider), "states");
            var table = f.GetValue(null);
            var tryGet = table.GetType().GetMethod("TryGetValue");
            var args = new object[] { dlg, null };
            if ((bool)tryGet.Invoke(table, args))
            {
                var st = args[1];
                st.GetType().GetField("value").SetValue(st, v);
                st.GetType().GetField("buffer").SetValue(st, v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        IEnumerable<int> Snap(TestContext t, string name)
        {
            string file = Path.Combine(dir, name + ".png");
            try { if (File.Exists(file)) File.Delete(file); } catch { }
            try { Messages.Clear(); } catch { }
            yield return 2;
            ScreenCapture.CaptureScreenshot(file);
            for (int k = 0; k < 120 && !File.Exists(file); k++) yield return 1;
            t.Check(File.Exists(file), name + ".png written");
            yield return 2;
        }

        static void Daylight(Map map)
        {
            int hour = GenLocalDate.HourOfDay(map);
            if (hour < 10 || hour > 13) Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ((35 - hour) % 24) * 2500);
            try { var wm = map.weatherManager; wm.curWeather = WeatherDefOf.Clear; wm.lastWeather = WeatherDefOf.Clear; wm.curWeatherAge = 10000; }
            catch (Exception e) { Log.Message("[JBTEST] weather: " + e.Message); }
        }

        static void Quiet()
        {
            try { foreach (var l in Find.LetterStack.LettersListForReading.ToList()) Find.LetterStack.RemoveLetter(l); } catch { }
            try { Messages.Clear(); } catch { }
            foreach (var w in Find.WindowStack.Windows.ToList()) if (!(w is ImmediateWindow)) w.Close(false);
        }

        static void Hide(bool on)
        {
            try
            {
                var root = Find.UIRoot;
                var f = AccessTools.Field(root.GetType(), "screenshotMode");
                var hnd = f?.GetValue(root);
                if (hnd != null) AccessTools.Field(hnd.GetType(), "active")?.SetValue(hnd, on);
            }
            catch (Exception e) { Log.Message("[JBTEST] screenshot mode: " + e.Message); }
        }
    }
}
#endif
