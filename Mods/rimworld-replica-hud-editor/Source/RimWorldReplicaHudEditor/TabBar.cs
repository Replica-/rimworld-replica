using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // Main tab buttons: your own order, some on a bar along the top, some hidden.
    public static class TabBar
    {
        public const float BarHeight = 35f;

        public static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static bool TopBarInUse => S.customTabs && S.tabs.Any(t => t.place == TabPlace.Top);

        // The saved list, with any buttons it doesn't know yet added in vanilla order.
        public static List<TabEntry> Entries()
        {
            List<MainButtonDef> all = DefDatabase<MainButtonDef>.AllDefsListForReading
                .Where(d => d.buttonVisible).OrderBy(d => d.order).ToList();
            S.tabs.RemoveAll(t => t.defName == null || !all.Any(d => d.defName == t.defName));
            foreach (MainButtonDef d in all)
            {
                if (!S.tabs.Any(t => t.defName == d.defName)) S.tabs.Add(new TabEntry { defName = d.defName, place = TabPlace.Bottom });
            }
            return S.tabs;
        }

        public static bool CanHide(string defName) => defName != MainButtonDefOf.Menu.defName;

        public static void DrawRow(List<MainButtonDef> defs, float y)
        {
            if (defs.Count == 0) return;
            float units = defs.Sum(d => d.minimized ? 0.5f : 1f);
            int full = (int)(UI.screenWidth / units);
            int x = 0;
            for (int i = 0; i < defs.Count; i++)
            {
                int w = defs[i].minimized ? full / 2 : full;
                if (i == defs.Count - 1) w = UI.screenWidth - x;
                defs[i].Worker.DoButton(new Rect(x, y, w, BarHeight + 1f));
                x += w;
            }
        }
    }

    [HarmonyPatch(typeof(MainButtonsRoot), "DoButtons")]
    public static class TabBarPatch
    {
        public static bool Prefix()
        {
            if (!TabBar.S.customTabs) return true;
            var bottom = new List<MainButtonDef>();
            var top = new List<MainButtonDef>();
            foreach (TabEntry t in TabBar.Entries())
            {
                MainButtonDef def = DefDatabase<MainButtonDef>.GetNamedSilentFail(t.defName);
                if (def == null || !def.Worker.Visible) continue;
                if (t.place == TabPlace.Hidden && TabBar.CanHide(t.defName)) continue;
                (t.place == TabPlace.Top ? top : bottom).Add(def);
            }
            GUI.color = Color.white;
            TabBar.DrawRow(bottom, UI.screenHeight - TabBar.BarHeight);
            TabBar.DrawRow(top, 0f);
            return false;
        }
    }
}
