using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimWorldReplicaDefensivePositions
{
    public class DefensivePositionsSettings : ModSettings
    {
        public bool showPawnButtons = true;
        public bool showToolbarButton = true;
        public int maxSetButtons = 6;
        public bool showScreenPanel = true;
        public PanelPlace panelPlace = PanelPlace.BelowColonistBar;
        public float belowBarOffset = 4f;
        public float panelX = 10f;
        public float panelY = 10f;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref showScreenPanel, "showScreenPanel", true);
            Scribe_Values.Look(ref panelPlace, "panelPlace", PanelPlace.BelowColonistBar);
            Scribe_Values.Look(ref belowBarOffset, "belowBarOffset", 4f);
            Scribe_Values.Look(ref panelX, "panelX", 10f);
            Scribe_Values.Look(ref panelY, "panelY", 10f);
            Scribe_Values.Look(ref showPawnButtons, "showPawnButtons", true);
            Scribe_Values.Look(ref showToolbarButton, "showToolbarButton", true);
            Scribe_Values.Look(ref maxSetButtons, "maxSetButtons", 6);
        }
    }

    public class RimWorldReplicaDefensivePositionsMod : Mod
    {
        public static DefensivePositionsSettings Settings;

        public RimWorldReplicaDefensivePositionsMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<DefensivePositionsSettings>();
            new Harmony("replica.rimworldreplicadefensivepositions").PatchAll(typeof(RimWorldReplicaDefensivePositionsMod).Assembly);
            Log.Message("[RimWorld Replica Defensive Positions] Loaded!");
        }

        public override string SettingsCategory() => "RimWorld Replica Defensive Positions";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var list = new Listing_Standard();
            list.Begin(inRect.LeftPart(0.6f));
            list.CheckboxLabeled("Position set buttons on screen", ref Settings.showScreenPanel,
                "One button per position set (click to man it, right-click for more), plus Save positions while pawns are selected.");
            if (Settings.showScreenPanel)
            {
                if (list.RadioButton("  Under the colonist bar", Settings.panelPlace == PanelPlace.BelowColonistBar))
                    Settings.panelPlace = PanelPlace.BelowColonistBar;
                if (list.RadioButton("  Top-left corner", Settings.panelPlace == PanelPlace.TopLeft))
                    Settings.panelPlace = PanelPlace.TopLeft;
                if (Settings.panelPlace == PanelPlace.BelowColonistBar)
                {
                    list.Label("  Gap below the colonist bar: " + Mathf.RoundToInt(Settings.belowBarOffset) + " px (raise it if need bars or markers sit below the portraits)");
                    Settings.belowBarOffset = Mathf.Round(list.Slider(Settings.belowBarOffset, -20f, 120f));
                }
                else
                {
                    list.Label("  Distance from the left edge: " + Mathf.RoundToInt(Settings.panelX) + " px");
                    Settings.panelX = Mathf.Round(list.Slider(Settings.panelX, 0f, 800f));
                    list.Label("  Distance from the top: " + Mathf.RoundToInt(Settings.panelY) + " px");
                    Settings.panelY = Mathf.Round(list.Slider(Settings.panelY, 0f, 600f));
                }
            }
            list.Gap();
            list.CheckboxLabeled("Buttons on selected pawns", ref Settings.showPawnButtons,
                "Save positions, and a Man button for each position set, when you select colonists or mechs.");
            list.Label("Man buttons shown on pawns: " + Settings.maxSetButtons);
            Settings.maxSetButtons = Mathf.RoundToInt(list.Slider(Settings.maxSetButtons, 0f, 12f));
            list.CheckboxLabeled("Castle button in the bottom-right toolbar", ref Settings.showToolbarButton,
                "Man or release any position set without selecting anyone first.");
            list.Gap();
            list.Label("Hotkeys for the first five sets: Options > Keyboard, \"man position set 1-5\".");
            list.End();
        }
    }
}
