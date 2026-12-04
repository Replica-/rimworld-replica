using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplicaHudEditor
{
    // Main tab buttons: your own order, some on a bar along the top, some hidden, and your own style.
    public static class TabBar
    {
        public const float BarHeight = 35f;

        public static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static bool TopBarInUse => S.customTabs && S.tabs.Any(t => t.place == TabPlace.Top);

        public static bool Coloured => S.themeEnabled && S.tabColours;

        // The button being drawn right now, while ours are styled.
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
                defs[i].Worker.DoButton(new Rect(x, y, w, BarHeight + 1f));
                x += w;
            }
        }

        // Our own look for a main tab button, in place of the game's dark atlas button.
        public static bool StyledButton(Rect rect, string label, float barPercent, SoundDef mouseoverSound)
        {
            Theme.EnsureColours();
            bool over = Mouse.IsOver(rect);
            bool open = Find.MainTabsRoot.OpenTab == drawing;
            SurfaceStyle style = S.tabStyle;
            if (open || over)
            {
                // Same shading, with the hover or open colour laid over it.
                style = style.Copy();
                Color c = open ? S.tabActive : S.tabHover;
                style.a = c;
                style.b = Color.Lerp(c, S.tabStyle.b, 0.5f);
            }
            style.Draw(rect);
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

    // Main buttons are drawn from MainButtonsOnGUI (DoButtons is small and private, so it may be inlined).
    [HarmonyPatch(typeof(MainButtonsRoot), nameof(MainButtonsRoot.MainButtonsOnGUI))]
    public static class TabBarPatch
    {
        public static bool Prefix()
        {
            if (!TabBar.S.customTabs) return true;
            if (Event.current.type == EventType.Layout) return false;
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

            // Hotkeys, as the game does it (hidden buttons keep theirs).
            foreach (MainButtonDef def in DefDatabase<MainButtonDef>.AllDefsListForReading.OrderBy(d => d.order))
            {
                if (!def.Worker.Disabled && def.hotKey != null && def.hotKey.KeyDownEvent)
                {
                    Event.current.Use();
                    def.Worker.InterfaceTryActivate();
                    break;
                }
            }
            return false;
        }
    }

    // Marks which main button is drawing, so its ButtonTextSubtle call gets our style.
    [HarmonyPatch(typeof(MainButtonWorker), nameof(MainButtonWorker.DoButton))]
    public static class TabButtonMark
    {
        public static void Prefix(MainButtonWorker __instance)
        {
            TabBar.drawing = TabBar.Coloured ? __instance.def : null;
        }

        public static void Finalizer() => TabBar.drawing = null;
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.ButtonTextSubtle))]
    public static class TabButtonColourPatch
    {
        public static bool Prefix(Rect rect, string label, float barPercent, SoundDef mouseoverSound, ref bool __result)
        {
            if (TabBar.drawing == null) return true;
            __result = TabBar.StyledButton(rect, label, barPercent, mouseoverSound);
            return false;
        }
    }

    // Disabled main buttons draw a plain atlas; give them the tab style (dimmed) too.
    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawAtlas), typeof(Rect), typeof(Texture2D))]
    public static class TabDisabledPatch
    {
        public static bool Prefix(Rect rect, Texture2D atlas)
        {
            if (TabBar.drawing == null || atlas != Widgets.ButtonSubtleAtlas) return true;
            Theme.EnsureColours();
            TabBar.S.tabStyle.Draw(rect, new Color(0.6f, 0.6f, 0.6f, 1f));
            return false;
        }
    }
}
