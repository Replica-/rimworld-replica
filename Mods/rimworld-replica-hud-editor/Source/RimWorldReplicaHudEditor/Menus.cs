using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // Architect search: while you type, the grid shows the matches from every category at once,
    // and the search box can take focus as soon as the menu opens.
    [HarmonyPatch(typeof(MainTabWindow_Architect), nameof(MainTabWindow_Architect.ExtraOnGUI))]
    public static class ArchitectAllResults
    {
        private static readonly AccessTools.FieldRef<MainTabWindow_Architect, QuickSearchWidget> Search =
            AccessTools.FieldRefAccess<MainTabWindow_Architect, QuickSearchWidget>("quickSearchWidget");
        private static readonly AccessTools.FieldRef<MainTabWindow_Architect, bool> UserForced =
            AccessTools.FieldRefAccess<MainTabWindow_Architect, bool>("userForcedSelectionDuringSearch");
        private static readonly AccessTools.FieldRef<MainTabWindow_Architect, List<ArchitectCategoryTab>> Panels =
            AccessTools.FieldRefAccess<MainTabWindow_Architect, List<ArchitectCategoryTab>>("desPanelsCached");
        private static readonly AccessTools.FieldRef<MainTabWindow_Architect, Designator> ForceActivated =
            AccessTools.FieldRefAccess<MainTabWindow_Architect, Designator>("forceActivatedCommand");
        private static readonly System.Reflection.MethodInfo DoInfoBox = AccessTools.Method(typeof(ArchitectCategoryTab), "DoInfoBox");

        public static QuickSearchWidget SearchOf(MainTabWindow_Architect w) => Search(w);

        public static bool Prefix(MainTabWindow_Architect __instance)
        {
            if (!RimWorldReplicaHudEditorMod.Settings.architectAllResults) return true;
            QuickSearchFilter filter = Search(__instance).filter;
            if (!filter.Active || UserForced(__instance)) return true;
            List<ArchitectCategoryTab> panels = Panels(__instance);
            if (panels == null || panels.Count == 0) return true;

            var matches = new List<Gizmo>();
            var seen = new HashSet<Designator>();
            foreach (ArchitectCategoryTab tab in panels)
            {
                if (!tab.Visible) continue;
                foreach (Designator d in tab.def.ResolvedAllowedDesignators)
                {
                    if (filter.Matches(d.Label) && seen.Add(d)) matches.Add(d);
                }
            }
            if (matches.Count == 0) return true;

            // The window's own ExtraOnGUI (base) does nothing we need; draw the combined grid instead.
            float bottom = UI.screenHeight - 35f - __instance.WinHeight;
            if (Find.DesignatorManager.SelectedDesignator != null)
            {
                Find.DesignatorManager.SelectedDesignator.DoExtraGuiControls(0f, bottom - 270f);
            }
            Designator force = ForceActivated(__instance);
            if (force == null && matches.Count == 1 && KeyBindingDefOf.Accept.KeyDownEvent) force = (Designator)matches[0];
            System.Func<Gizmo, bool> activator = force == null ? null : (System.Func<Gizmo, bool>)(g => g == force);
            GizmoGridDrawer.DrawGizmoGrid(matches, 210f, out Gizmo mouseover, activator, g => true, null);
            if (mouseover == null) mouseover = Find.DesignatorManager.SelectedDesignator;
            DoInfoBox.Invoke(panels[0], new object[] { ArchitectCategoryTab.InfoRect, mouseover as Designator });
            ForceActivated(__instance) = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(MainTabWindow_Architect), nameof(MainTabWindow_Architect.PreOpen))]
    public static class ArchitectFocusSearch
    {
        private static readonly AccessTools.FieldRef<MainTabWindow_Architect, bool> DidInitialUnfocus =
            AccessTools.FieldRefAccess<MainTabWindow_Architect, bool>("didInitialUnfocus");

        public static void Postfix(MainTabWindow_Architect __instance)
        {
            if (!RimWorldReplicaHudEditorMod.Settings.architectFocusSearch) return;
            DidInitialUnfocus(__instance) = true;
            ArchitectAllResults.SearchOf(__instance).Focus();
        }
    }

    // How much of each material you have (and how much it takes) in the build material menu.
    [HarmonyPatch(typeof(Designator_Build), nameof(Designator_Build.ProcessInput))]
    public static class MaterialCountsPatch
    {
        public static Designator_Build building;

        public static void Prefix(Designator_Build __instance) => building = __instance;
        public static void Finalizer() => building = null;
    }

    [HarmonyPatch(typeof(WindowStack), nameof(WindowStack.Add))]
    public static class MaterialCountsMenu
    {
        private static readonly AccessTools.FieldRef<FloatMenu, List<FloatMenuOption>> Options =
            AccessTools.FieldRefAccess<FloatMenu, List<FloatMenuOption>>("options");
        private static readonly AccessTools.FieldRef<FloatMenuOption, ThingDef> ShownItem =
            AccessTools.FieldRefAccess<FloatMenuOption, ThingDef>("shownItem");

        public static void Prefix(Window window)
        {
            Designator_Build des = MaterialCountsPatch.building;
            if (des == null || !(window is FloatMenu menu) || !RimWorldReplicaHudEditorMod.Settings.materialCounts) return;
            if (!(des.PlacingDef is ThingDef built) || Find.CurrentMap == null) return;
            foreach (FloatMenuOption opt in Options(menu))
            {
                ThingDef stuff = ShownItem(opt);
                if (stuff == null || !stuff.IsStuff) continue;
                int have = Find.CurrentMap.resourceCounter.GetCount(stuff);
                int need = built.CostListAdjusted(stuff).FirstOrDefault(c => c.thingDef == stuff)?.count ?? 0;
                opt.Label = opt.Label + " (" + have + (need > 0 ? ", need " + need : "") + ")";
            }
        }
    }

    // Item names coloured by quality in trade and transfer lists.
    public static class QualityColours
    {
        public static readonly Color[] Defaults =
        {
            new Color(0.55f, 0.35f, 0.3f),   // awful
            new Color(0.65f, 0.65f, 0.65f),  // poor
            Color.white,                     // normal
            new Color(0.45f, 0.85f, 0.4f),   // good
            new Color(0.35f, 0.65f, 1f),     // excellent
            new Color(0.75f, 0.45f, 1f),     // masterwork
            new Color(1f, 0.65f, 0.2f),      // legendary
        };

        public static List<Color> List
        {
            get
            {
                UiSettings s = RimWorldReplicaHudEditorMod.Settings;
                if (s.qualityColourList == null || s.qualityColourList.Count != Defaults.Length) s.qualityColourList = Defaults.ToList();
                return s.qualityColourList;
            }
        }

        public static Color For(QualityCategory q) => List[(int)q];
    }

    [HarmonyPatch(typeof(TransferableUIUtility), nameof(TransferableUIUtility.DrawTransferableInfo))]
    public static class QualityColoursPatch
    {
        public static void Prefix(Transferable trad, ref Color labelColor)
        {
            if (!RimWorldReplicaHudEditorMod.Settings.qualityColours || labelColor != Color.white) return;
            if (trad == null || !trad.HasAnyThing) return;
            if (trad.AnyThing.TryGetQuality(out QualityCategory q)) labelColor = QualityColours.For(q);
        }
    }
}
