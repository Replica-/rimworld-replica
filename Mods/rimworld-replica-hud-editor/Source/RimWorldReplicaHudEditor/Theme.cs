using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // Colours for window backgrounds and borders, panel sections and the mouse-over highlight.
    public static class Theme
    {
        public static Color VanillaWindowFill, VanillaWindowBorder, VanillaSectionFill, VanillaSectionBorder;

        static Theme()
        {
            VanillaWindowFill = Widgets.WindowBGFillColor;
            VanillaWindowBorder = (Color)AccessTools.Field(typeof(Widgets), "WindowBGBorderColor").GetValue(null);
            VanillaSectionFill = Widgets.MenuSectionBGFillColor;
            VanillaSectionBorder = (Color)AccessTools.Field(typeof(Widgets), "MenuSectionBGBorderColor").GetValue(null);
        }

        public static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static bool On => S.themeEnabled;

        public static void EnsureColours()
        {
            if (S.themeColoursSet) return;
            ApplyPreset(Presets[0]);
        }

        public class Preset
        {
            public string name;
            public Color windowFill, windowBorder, sectionFill, sectionBorder, highlight;
        }

        public static Preset[] Presets => new[]
        {
            new Preset { name = "Vanilla", windowFill = VanillaWindowFill, windowBorder = VanillaWindowBorder,
                sectionFill = VanillaSectionFill, sectionBorder = VanillaSectionBorder, highlight = Color.white },
            new Preset { name = "Midnight", windowFill = new Color(0.06f, 0.07f, 0.09f, 0.97f), windowBorder = new Color(0.25f, 0.3f, 0.38f),
                sectionFill = new Color(0.1f, 0.11f, 0.14f), sectionBorder = new Color(0.2f, 0.24f, 0.3f), highlight = new Color(0.6f, 0.8f, 1f) },
            new Preset { name = "Slate blue", windowFill = new Color(0.12f, 0.15f, 0.21f, 0.97f), windowBorder = new Color(0.42f, 0.52f, 0.7f),
                sectionFill = new Color(0.16f, 0.2f, 0.27f), sectionBorder = new Color(0.32f, 0.4f, 0.53f), highlight = new Color(0.7f, 0.85f, 1f) },
            new Preset { name = "Mint", windowFill = new Color(0.09f, 0.14f, 0.13f, 0.97f), windowBorder = new Color(0.35f, 0.62f, 0.52f),
                sectionFill = new Color(0.12f, 0.19f, 0.17f), sectionBorder = new Color(0.27f, 0.45f, 0.39f), highlight = new Color(0.65f, 1f, 0.85f) },
            new Preset { name = "Warm brass", windowFill = new Color(0.14f, 0.12f, 0.09f, 0.97f), windowBorder = new Color(0.66f, 0.53f, 0.3f),
                sectionFill = new Color(0.19f, 0.16f, 0.12f), sectionBorder = new Color(0.45f, 0.37f, 0.22f), highlight = new Color(1f, 0.85f, 0.55f) },
            new Preset { name = "Glass", windowFill = new Color(0.08f, 0.09f, 0.1f, 0.8f), windowBorder = new Color(0.5f, 0.55f, 0.6f, 0.8f),
                sectionFill = new Color(0.13f, 0.14f, 0.16f, 0.7f), sectionBorder = new Color(0.35f, 0.38f, 0.42f, 0.7f), highlight = Color.white },
        };

        public static void ApplyPreset(Preset p)
        {
            S.windowFill = p.windowFill;
            S.windowBorder = p.windowBorder;
            S.sectionFill = p.sectionFill;
            S.sectionBorder = p.sectionBorder;
            S.highlight = p.highlight;
            S.themeColoursSet = true;
            // Main tab bar colours to match.
            S.tabFill = p.sectionFill;
            S.tabHover = Color.Lerp(p.sectionFill, p.highlight, 0.18f);
            S.tabActive = Color.Lerp(p.sectionFill, p.windowBorder, 0.45f);
            S.tabBorder = p.sectionBorder;
            S.tabText = Color.white;
        }

        public static void Fill(Rect rect, Color fill, Color border)
        {
            Color old = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(rect, BaseContent.WhiteTex);
            GUI.color = border;
            Widgets.DrawBox(rect);
            GUI.color = old;
        }
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), typeof(Rect))]
    public static class WindowBackgroundPatch
    {
        public static bool Prefix(Rect rect)
        {
            if (!Theme.On) return true;
            Theme.EnsureColours();
            Theme.Fill(rect, Theme.S.windowFill, Theme.S.windowBorder);
            GUI.color = Color.white;
            return false;
        }
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), typeof(Rect), typeof(Color))]
    public static class WindowBackgroundTintPatch
    {
        public static bool Prefix(Rect rect, Color colorFactor)
        {
            if (!Theme.On) return true;
            Theme.EnsureColours();
            Theme.Fill(rect, Theme.S.windowFill * colorFactor, Theme.S.windowBorder * colorFactor);
            return false;
        }
    }

    // The call windows make; patched too in case the small Widgets method gets inlined into it.
    [HarmonyPatch(typeof(DefaultWindowDrawing), nameof(DefaultWindowDrawing.DoWindowBackground))]
    public static class WindowDrawingPatch
    {
        public static bool Prefix(Rect rect) => WindowBackgroundPatch.Prefix(rect);
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawMenuSection))]
    public static class MenuSectionPatch
    {
        public static bool Prefix(Rect rect)
        {
            if (!Theme.On) return true;
            Theme.EnsureColours();
            Theme.Fill(rect, Theme.S.sectionFill, Theme.S.sectionBorder);
            GUI.color = Color.white;
            return false;
        }
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawHighlight), typeof(Rect))]
    public static class HighlightPatch
    {
        public static bool Prefix(Rect rect)
        {
            if (!Theme.On) return true;
            Color old = GUI.color;
            GUI.color = Theme.S.highlight;
            GUI.DrawTexture(rect, TexUI.HighlightTex);
            GUI.color = old;
            return false;
        }
    }
}
