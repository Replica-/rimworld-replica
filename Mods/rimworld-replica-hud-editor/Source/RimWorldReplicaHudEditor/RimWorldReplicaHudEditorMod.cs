using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    public enum TabPlace { Bottom, Top, Hidden }

    // Where one HUD element has been moved to, its size, and whether it is hidden.
    public class ElementLayout : IExposable
    {
        public string key;
        public Vector2 offset;
        public float scale = 1f;
        public bool hidden;

        public bool IsDefault => offset == Vector2.zero && Mathf.Approximately(scale, 1f) && !hidden;

        public void ExposeData()
        {
            Scribe_Values.Look(ref key, "key");
            Scribe_Values.Look(ref offset, "offset");
            Scribe_Values.Look(ref scale, "scale", 1f);
            Scribe_Values.Look(ref hidden, "hidden");
        }
    }

    public class TabEntry : IExposable
    {
        public string defName;
        public TabPlace place;

        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "defName");
            Scribe_Values.Look(ref place, "place");
        }
    }

    public class UiSettings : ModSettings
    {
        // HUD layout
        public List<ElementLayout> layouts = new List<ElementLayout>();
        public bool showEditButton = true;

        // Main tab bar
        public bool customTabs;
        public List<TabEntry> tabs = new List<TabEntry>();
        public bool shiftForTopBar = true;

        // Bottom-right readouts
        public bool showPlaySettings = true;
        public bool showTimeControls = true;
        public bool showDate = true;
        public bool showWeather = true;
        public bool showTemperature = true;
        public bool showConditions = true;

        // Colour theme
        public bool themeEnabled;
        public bool themeColoursSet;
        public SurfaceStyle windowStyle = new SurfaceStyle();
        public SurfaceStyle sectionStyle = new SurfaceStyle();
        public SurfaceStyle tabStyle = new SurfaceStyle();
        public SurfaceStyle hudStyle = new SurfaceStyle();
        public Color highlight = Color.white;
        public bool tabColours = true;
        public Color tabHover = new Color(0.22f, 0.26f, 0.32f, 0.95f);
        public Color tabActive = new Color(0.28f, 0.36f, 0.46f, 0.95f);
        public Color tabText = Color.white;

        // Sky dial
        public bool skyDial = true;
        public bool skyDialHidesReadouts = true;

        // Pawn info
        public bool pawnHud = true;
        public bool pawnHudSkills = true;
        public bool bodyHealth = true;
        public bool bodyHealthMinimised;

        // Menus
        public bool architectAllResults = true;
        public bool architectFocusSearch;
        public bool materialCounts = true;
        public bool qualityColours = true;
        public List<Color> qualityColourList;

        // Extras
        public bool scheduleTimeBar = true;
        public bool scheduleTimeLine = true;
        public bool wealthButton = true;
        public bool wealthRaidPoints = true;

        public ElementLayout Layout(string key)
        {
            for (int i = 0; i < layouts.Count; i++)
            {
                if (layouts[i].key == key) return layouts[i];
            }
            var l = new ElementLayout { key = key };
            layouts.Add(l);
            return l;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref layouts, "layouts", LookMode.Deep);
            Scribe_Values.Look(ref showEditButton, "showEditButton", true);

            Scribe_Values.Look(ref customTabs, "customTabs");
            Scribe_Collections.Look(ref tabs, "tabs", LookMode.Deep);
            Scribe_Values.Look(ref shiftForTopBar, "shiftForTopBar", true);

            Scribe_Values.Look(ref showPlaySettings, "showPlaySettings", true);
            Scribe_Values.Look(ref showTimeControls, "showTimeControls", true);
            Scribe_Values.Look(ref showDate, "showDate", true);
            Scribe_Values.Look(ref showWeather, "showWeather", true);
            Scribe_Values.Look(ref showTemperature, "showTemperature", true);
            Scribe_Values.Look(ref showConditions, "showConditions", true);

            Scribe_Values.Look(ref themeEnabled, "themeEnabled");
            Scribe_Values.Look(ref themeColoursSet, "themeColoursSet");
            Scribe_Deep.Look(ref windowStyle, "windowStyle");
            Scribe_Deep.Look(ref sectionStyle, "sectionStyle");
            Scribe_Deep.Look(ref tabStyle, "tabStyle");
            Scribe_Deep.Look(ref hudStyle, "hudStyle");
            Scribe_Values.Look(ref highlight, "highlight", Color.white);
            Scribe_Values.Look(ref tabColours, "tabColours2", true);
            Scribe_Values.Look(ref tabHover, "tabHover", new Color(0.22f, 0.26f, 0.32f, 0.95f));
            Scribe_Values.Look(ref tabActive, "tabActive", new Color(0.28f, 0.36f, 0.46f, 0.95f));
            Scribe_Values.Look(ref tabText, "tabText", Color.white);
            Scribe_Values.Look(ref skyDial, "skyDial", true);
            Scribe_Values.Look(ref skyDialHidesReadouts, "skyDialHidesReadouts", true);

            Scribe_Values.Look(ref pawnHud, "pawnHud", true);
            Scribe_Values.Look(ref pawnHudSkills, "pawnHudSkills", true);
            Scribe_Values.Look(ref bodyHealth, "bodyHealth", true);
            Scribe_Values.Look(ref bodyHealthMinimised, "bodyHealthMinimised");

            Scribe_Values.Look(ref architectAllResults, "architectAllResults", true);
            Scribe_Values.Look(ref architectFocusSearch, "architectFocusSearch");
            Scribe_Values.Look(ref materialCounts, "materialCounts", true);
            Scribe_Values.Look(ref qualityColours, "qualityColours", true);
            Scribe_Collections.Look(ref qualityColourList, "qualityColourList", LookMode.Value);

            Scribe_Values.Look(ref scheduleTimeBar, "scheduleTimeBar", true);
            Scribe_Values.Look(ref scheduleTimeLine, "scheduleTimeLine", true);
            Scribe_Values.Look(ref wealthButton, "wealthButton", true);
            Scribe_Values.Look(ref wealthRaidPoints, "wealthRaidPoints", true);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (layouts == null) layouts = new List<ElementLayout>();
                if (tabs == null) tabs = new List<TabEntry>();
                if (windowStyle == null || sectionStyle == null || tabStyle == null || hudStyle == null)
                {
                    windowStyle = windowStyle ?? new SurfaceStyle();
                    sectionStyle = sectionStyle ?? new SurfaceStyle();
                    tabStyle = tabStyle ?? new SurfaceStyle();
                    hudStyle = hudStyle ?? new SurfaceStyle();
                    themeColoursSet = false;
                }
            }
        }
    }

    public class RimWorldReplicaHudEditorMod : Mod
    {
        public static UiSettings Settings;
        public static RimWorldReplicaHudEditorMod Instance;

        public RimWorldReplicaHudEditorMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<UiSettings>();
            new Harmony("replica.rimworldreplicahudeditor").PatchAll(typeof(RimWorldReplicaHudEditorMod).Assembly);
            Log.Message("[RimWorld Replica UI] Loaded!");
        }

        public static void Save() => Instance.WriteSettings();

        public override string SettingsCategory() => "RimWorld Replica UI";

        public override void DoSettingsWindowContents(Rect inRect) => SettingsUI.Draw(inRect);
    }
}
