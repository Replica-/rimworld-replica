using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    public enum Shade { Flat, GradientDown, GradientUp, GradientAcross, Bevel, Glass, InnerShadow }

    // How one kind of surface (windows, panel sections, tab buttons, HUD panels) is painted.
    public class SurfaceStyle : IExposable
    {
        public Shade shade = Shade.Flat;
        public Color a = new Color(0.08f, 0.09f, 0.11f, 0.95f);
        public Color b = new Color(0.15f, 0.17f, 0.2f, 0.95f);
        public Color border = new Color(0.4f, 0.45f, 0.5f);
        public float borderWidth = 1f;

        public bool UsesSecondColour => shade != Shade.Flat && shade != Shade.InnerShadow;

        public SurfaceStyle Copy() => (SurfaceStyle)MemberwiseClone();

        public void Set(Shade s, Color a, Color b, Color border, float borderWidth = 1f)
        {
            shade = s; this.a = a; this.b = b; this.border = border; this.borderWidth = borderWidth;
        }

        public void Draw(Rect r) => Draw(r, Color.white);

        public void Draw(Rect r, Color factor)
        {
            Color old = GUI.color;
            Color ca = a * factor, cb = b * factor, cborder = border * factor;
            switch (shade)
            {
                case Shade.Flat:
                    Fill(r, ca);
                    break;
                case Shade.GradientDown:
                    Fill(r, ca);
                    Tex(r, Theme.GradDown, cb);
                    break;
                case Shade.GradientUp:
                    Fill(r, ca);
                    Tex(r, Theme.GradUp, cb);
                    break;
                case Shade.GradientAcross:
                    Fill(r, ca);
                    Tex(r, Theme.GradAcross, cb);
                    break;
                case Shade.Bevel:
                    Fill(r, ca);
                    Tex(r, Theme.GradDown, cb);
                    float bw = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.08f, 1f, 3f);
                    Fill(new Rect(r.x, r.y, r.width, bw), new Color(1f, 1f, 1f, 0.16f * factor.a));
                    Fill(new Rect(r.x, r.y, bw, r.height), new Color(1f, 1f, 1f, 0.1f * factor.a));
                    Fill(new Rect(r.x, r.yMax - bw, r.width, bw), new Color(0f, 0f, 0f, 0.35f * factor.a));
                    Fill(new Rect(r.xMax - bw, r.y, bw, r.height), new Color(0f, 0f, 0f, 0.25f * factor.a));
                    break;
                case Shade.Glass:
                    Fill(r, ca);
                    Tex(r, Theme.GradDown, cb);
                    Tex(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, Mathf.Min(r.height * 0.45f, 60f)), Theme.GradUp, new Color(1f, 1f, 1f, 0.13f * factor.a));
                    Fill(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 1f), new Color(1f, 1f, 1f, 0.22f * factor.a));
                    break;
                case Shade.InnerShadow:
                    Fill(r, ca);
                    float depth = Mathf.Min(10f, Mathf.Min(r.width, r.height) / 4f);
                    for (int i = 0; i < depth; i++)
                    {
                        Color s = new Color(0f, 0f, 0f, 0.07f * factor.a * (1f - i / depth));
                        Rect e = r.ContractedBy(i);
                        Fill(new Rect(e.x, e.y, e.width, 1f), s);
                        Fill(new Rect(e.x, e.yMax - 1f, e.width, 1f), s);
                        Fill(new Rect(e.x, e.y + 1f, 1f, e.height - 2f), s);
                        Fill(new Rect(e.xMax - 1f, e.y + 1f, 1f, e.height - 2f), s);
                    }
                    break;
            }
            if (borderWidth >= 0.5f)
            {
                GUI.color = cborder;
                Widgets.DrawBox(r, Mathf.RoundToInt(borderWidth));
            }
            GUI.color = old;
        }

        private static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, BaseContent.WhiteTex);
        }

        private static void Tex(Rect r, Texture2D t, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref shade, "shade");
            Scribe_Values.Look(ref a, "a");
            Scribe_Values.Look(ref b, "b");
            Scribe_Values.Look(ref border, "border");
            Scribe_Values.Look(ref borderWidth, "borderWidth", 1f);
        }
    }

    // Colours and shading for windows, panel sections, the main tab buttons, this mod's HUD panels
    // and the mouse-over highlight.
    public static class Theme
    {
        public static Color VanillaWindowFill, VanillaWindowBorder, VanillaSectionFill, VanillaSectionBorder;

        private static Texture2D gradDown, gradUp, gradAcross;

        // White textures whose opacity runs 0 -> 1, used to blend a second colour over the first.
        public static Texture2D GradDown => gradDown ?? (gradDown = Gradient(true, false));
        public static Texture2D GradUp => gradUp ?? (gradUp = Gradient(true, true));
        public static Texture2D GradAcross => gradAcross ?? (gradAcross = Gradient(false, false));

        private static Texture2D Gradient(bool vertical, bool reverse)
        {
            const int n = 64;
            var t = new Texture2D(vertical ? 1 : n, vertical ? n : 1, TextureFormat.ARGB32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            for (int i = 0; i < n; i++)
            {
                // Texture rows count from the bottom; GUI draws row n-1 at the top.
                float f = i / (float)(n - 1);
                float alpha = vertical ? (reverse ? f : 1f - f) : (reverse ? 1f - f : f);
                if (vertical) t.SetPixel(0, i, new Color(1f, 1f, 1f, alpha));
                else t.SetPixel(i, 0, new Color(1f, 1f, 1f, alpha));
            }
            t.Apply();
            return t;
        }

        static Theme()
        {
            VanillaWindowFill = Widgets.WindowBGFillColor;
            VanillaWindowBorder = (Color)AccessTools.Field(typeof(Widgets), "WindowBGBorderColor").GetValue(null);
            VanillaSectionFill = Widgets.MenuSectionBGFillColor;
            VanillaSectionBorder = (Color)AccessTools.Field(typeof(Widgets), "MenuSectionBGBorderColor").GetValue(null);
        }

        public static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static bool On => S.themeEnabled;

        // Background for this mod's HUD panels.
        public static void DrawHudPanel(Rect r)
        {
            if (On)
            {
                EnsureColours();
                S.hudStyle.Draw(r);
                GUI.color = Color.white;
            }
            else
            {
                Widgets.DrawWindowBackground(r);
            }
        }

        public static void EnsureColours()
        {
            if (S.themeColoursSet) return;
            Presets[0].apply();
        }

        public class Preset
        {
            public string name;
            public System.Action apply;
        }

        private static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);

        private static void Tabs(Color hover, Color active, Color text)
        {
            S.tabHover = hover; S.tabActive = active; S.tabText = text; S.themeColoursSet = true;
        }

        public static Preset[] Presets => new[]
        {
            new Preset { name = "Vanilla", apply = () =>
            {
                S.windowStyle.Set(Shade.Flat, VanillaWindowFill, VanillaWindowFill, VanillaWindowBorder);
                S.sectionStyle.Set(Shade.Flat, VanillaSectionFill, VanillaSectionFill, VanillaSectionBorder);
                S.tabStyle.Set(Shade.GradientDown, C(0.16f, 0.18f, 0.2f, 0.95f), C(0.09f, 0.1f, 0.11f, 0.95f), C(0.3f, 0.32f, 0.35f));
                S.hudStyle.Set(Shade.Flat, VanillaWindowFill, VanillaWindowFill, VanillaWindowBorder);
                S.highlight = Color.white;
                Tabs(C(0.25f, 0.27f, 0.3f, 0.95f), C(0.3f, 0.34f, 0.4f, 0.95f), Color.white);
            } },
            new Preset { name = "Midnight glass", apply = () =>
            {
                S.windowStyle.Set(Shade.Glass, C(0.1f, 0.12f, 0.17f, 0.96f), C(0.03f, 0.04f, 0.06f, 0.96f), C(0.3f, 0.38f, 0.5f));
                S.sectionStyle.Set(Shade.InnerShadow, C(0.08f, 0.09f, 0.12f), C(0.08f, 0.09f, 0.12f), C(0.2f, 0.25f, 0.32f));
                S.tabStyle.Set(Shade.Glass, C(0.13f, 0.16f, 0.22f, 0.97f), C(0.04f, 0.05f, 0.08f, 0.97f), C(0.25f, 0.32f, 0.42f));
                S.hudStyle.Set(Shade.Glass, C(0.1f, 0.12f, 0.17f, 0.85f), C(0.03f, 0.04f, 0.06f, 0.85f), C(0.3f, 0.38f, 0.5f, 0.9f));
                S.highlight = C(0.6f, 0.8f, 1f);
                Tabs(C(0.18f, 0.24f, 0.34f, 0.97f), C(0.22f, 0.36f, 0.55f, 0.97f), C(0.85f, 0.92f, 1f));
            } },
            new Preset { name = "Slate bevel", apply = () =>
            {
                S.windowStyle.Set(Shade.Bevel, C(0.2f, 0.24f, 0.31f, 0.97f), C(0.12f, 0.15f, 0.2f, 0.97f), C(0.42f, 0.52f, 0.7f));
                S.sectionStyle.Set(Shade.GradientDown, C(0.17f, 0.21f, 0.28f), C(0.13f, 0.16f, 0.21f), C(0.32f, 0.4f, 0.53f));
                S.tabStyle.Set(Shade.Bevel, C(0.25f, 0.3f, 0.4f, 0.97f), C(0.15f, 0.18f, 0.25f, 0.97f), C(0.35f, 0.42f, 0.55f));
                S.hudStyle.Set(Shade.Bevel, C(0.2f, 0.24f, 0.31f, 0.9f), C(0.12f, 0.15f, 0.2f, 0.9f), C(0.42f, 0.52f, 0.7f));
                S.highlight = C(0.7f, 0.85f, 1f);
                Tabs(C(0.32f, 0.38f, 0.5f, 0.97f), C(0.38f, 0.5f, 0.7f, 0.97f), Color.white);
            } },
            new Preset { name = "Mint fade", apply = () =>
            {
                S.windowStyle.Set(Shade.GradientDown, C(0.11f, 0.18f, 0.17f, 0.97f), C(0.05f, 0.09f, 0.08f, 0.97f), C(0.35f, 0.62f, 0.52f));
                S.sectionStyle.Set(Shade.Flat, C(0.1f, 0.16f, 0.15f), C(0.1f, 0.16f, 0.15f), C(0.27f, 0.45f, 0.39f));
                S.tabStyle.Set(Shade.GradientUp, C(0.16f, 0.3f, 0.27f, 0.96f), C(0.06f, 0.11f, 0.1f, 0.96f), C(0.27f, 0.45f, 0.39f));
                S.hudStyle.Set(Shade.GradientDown, C(0.11f, 0.18f, 0.17f, 0.88f), C(0.05f, 0.09f, 0.08f, 0.88f), C(0.35f, 0.62f, 0.52f));
                S.highlight = C(0.65f, 1f, 0.85f);
                Tabs(C(0.2f, 0.38f, 0.33f, 0.96f), C(0.25f, 0.5f, 0.42f, 0.96f), C(0.9f, 1f, 0.95f));
            } },
            new Preset { name = "Warm brass", apply = () =>
            {
                S.windowStyle.Set(Shade.Bevel, C(0.2f, 0.16f, 0.11f, 0.97f), C(0.11f, 0.09f, 0.06f, 0.97f), C(0.66f, 0.53f, 0.3f), 2f);
                S.sectionStyle.Set(Shade.InnerShadow, C(0.16f, 0.13f, 0.1f), C(0.16f, 0.13f, 0.1f), C(0.45f, 0.37f, 0.22f));
                S.tabStyle.Set(Shade.Bevel, C(0.3f, 0.23f, 0.14f, 0.97f), C(0.15f, 0.12f, 0.08f, 0.97f), C(0.55f, 0.44f, 0.25f));
                S.hudStyle.Set(Shade.Bevel, C(0.2f, 0.16f, 0.11f, 0.9f), C(0.11f, 0.09f, 0.06f, 0.9f), C(0.66f, 0.53f, 0.3f));
                S.highlight = C(1f, 0.85f, 0.55f);
                Tabs(C(0.38f, 0.3f, 0.18f, 0.97f), C(0.5f, 0.38f, 0.2f, 0.97f), C(1f, 0.93f, 0.8f));
            } },
            new Preset { name = "Sunset", apply = () =>
            {
                S.windowStyle.Set(Shade.GradientAcross, C(0.16f, 0.08f, 0.14f, 0.96f), C(0.2f, 0.11f, 0.06f, 0.96f), C(0.7f, 0.4f, 0.3f));
                S.sectionStyle.Set(Shade.GradientDown, C(0.14f, 0.08f, 0.11f), C(0.1f, 0.06f, 0.07f), C(0.45f, 0.27f, 0.22f));
                S.tabStyle.Set(Shade.Glass, C(0.35f, 0.15f, 0.2f, 0.96f), C(0.18f, 0.08f, 0.06f, 0.96f), C(0.6f, 0.35f, 0.28f));
                S.hudStyle.Set(Shade.GradientAcross, C(0.16f, 0.08f, 0.14f, 0.88f), C(0.2f, 0.11f, 0.06f, 0.88f), C(0.7f, 0.4f, 0.3f));
                S.highlight = C(1f, 0.75f, 0.6f);
                Tabs(C(0.45f, 0.2f, 0.22f, 0.96f), C(0.6f, 0.3f, 0.18f, 0.96f), C(1f, 0.92f, 0.85f));
            } },
            new Preset { name = "Clear glass", apply = () =>
            {
                S.windowStyle.Set(Shade.Glass, C(0.12f, 0.13f, 0.15f, 0.82f), C(0.05f, 0.05f, 0.06f, 0.82f), C(0.55f, 0.6f, 0.65f, 0.8f));
                S.sectionStyle.Set(Shade.Flat, C(0.13f, 0.14f, 0.16f, 0.7f), C(0.13f, 0.14f, 0.16f, 0.7f), C(0.35f, 0.38f, 0.42f, 0.7f));
                S.tabStyle.Set(Shade.Glass, C(0.15f, 0.16f, 0.18f, 0.8f), C(0.05f, 0.05f, 0.06f, 0.8f), C(0.45f, 0.48f, 0.52f, 0.8f));
                S.hudStyle.Set(Shade.Glass, C(0.12f, 0.13f, 0.15f, 0.7f), C(0.05f, 0.05f, 0.06f, 0.7f), C(0.55f, 0.6f, 0.65f, 0.7f));
                S.highlight = Color.white;
                Tabs(C(0.25f, 0.27f, 0.3f, 0.85f), C(0.32f, 0.36f, 0.42f, 0.9f), Color.white);
            } },
        };
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.DrawWindowBackground), typeof(Rect))]
    public static class WindowBackgroundPatch
    {
        public static bool Prefix(Rect rect)
        {
            if (!Theme.On) return true;
            Theme.EnsureColours();
            Theme.S.windowStyle.Draw(rect);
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
            Color old = GUI.color;
            Theme.S.windowStyle.Draw(rect, colorFactor);
            GUI.color = old;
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
            Theme.S.sectionStyle.Draw(rect);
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
