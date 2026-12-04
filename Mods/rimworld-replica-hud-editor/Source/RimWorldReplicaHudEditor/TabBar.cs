using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplicaHudEditor
{
    // Main tab buttons: your own order, some on a bar along the top, some hidden, and your own colours.
    public static class TabBar
    {
        public const float BarHeight = 35f;

        public static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static bool TopBarInUse => S.customTabs && S.tabs.Any(t => t.place == TabPlace.Top);

        public static bool Coloured => S.themeEnabled && S.tabColours;

        // The button being drawn right now, while ours are coloured.
        public static MainButtonDef drawing;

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
                drawing = Coloured ? defs[i] : null;
                try
                {
                    defs[i].Worker.DoButton(new Rect(x, y, w, BarHeight + 1f));
                }
                finally
                {
                    drawing = null;
                }
                x += w;
            }
        }

        // Our own look for a main tab button, in place of the game's dark atlas button.
        public static bool ColouredButton(Rect rect, string label, float barPercent, SoundDef mouseoverSound)
        {
            bool over = Mouse.IsOver(rect);
            bool open = Find.MainTabsRoot.OpenTab == drawing;
            Color fill = open ? S.tabActive : over ? S.tabHover : S.tabFill;
            Theme.Fill(rect, fill, S.tabBorder);
            if (barPercent > 0.001f)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.yMax - 5f, (rect.width - 2f) * barPercent, 4f),
                    Color.Lerp(S.tabActive, S.tabText, 0.5f));
            }
            if (!label.NullOrEmpty())
            {
                Color old = GUI.color;
                GUI.color = S.tabText;
                Text.Anchor = TextAnchor.MiddleCenter;
                Rect lr = rect;
                if (over) lr.y -= 1f;
                Widgets.Label(lr, label);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = old;
            }
            if (mouseoverSound != null) MouseoverSounds.DoRegion(rect, mouseoverSound);
            return Widgets.ButtonInvisible(rect, false);
        }
    }

    [HarmonyPatch(typeof(MainButtonsRoot), "DoButtons")]
    public static class TabBarPatch
    {
        public static bool Prefix()
        {
            if (!TabBar.S.customTabs && !TabBar.Coloured) return true;
            var bottom = new List<MainButtonDef>();
            var top = new List<MainButtonDef>();
            if (TabBar.S.customTabs)
            {
                foreach (TabEntry t in TabBar.Entries())
                {
                    MainButtonDef def = DefDatabase<MainButtonDef>.GetNamedSilentFail(t.defName);
                    if (def == null || !def.Worker.Visible) continue;
                    if (t.place == TabPlace.Hidden && TabBar.CanHide(t.defName)) continue;
                    (t.place == TabPlace.Top ? top : bottom).Add(def);
                }
            }
            else
            {
                bottom.AddRange(DefDatabase<MainButtonDef>.AllDefsListForReading.Where(d => d.Worker.Visible).OrderBy(d => d.order));
            }
            GUI.color = Color.white;
            TabBar.DrawRow(bottom, UI.screenHeight - TabBar.BarHeight);
            TabBar.DrawRow(top, 0f);
            return false;
        }
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonTextSubtle))]
    public static class TabButtonColourPatch
    {
        public static bool Prefix(Rect rect, string label, float barPercent, SoundDef mouseoverSound, ref bool __result)
        {
            if (TabBar.drawing == null) return true;
            __result = TabBar.ColouredButton(rect, label, barPercent, mouseoverSound);
            return false;
        }
    }
}
