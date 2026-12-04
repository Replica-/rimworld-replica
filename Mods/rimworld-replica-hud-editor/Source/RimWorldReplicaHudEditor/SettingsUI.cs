using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    public static class SettingsUI
    {
        private static Vector2 scroll;
        private static float viewHeight = 2000f;
        private static bool showQualityColours;

        private static readonly string[] QualityNames = { "Awful", "Poor", "Normal", "Good", "Excellent", "Masterwork", "Legendary" };

        private static UiSettings S => RimWorldReplicaHudEditorMod.Settings;

        public static void Draw(Rect inRect)
        {
            Rect view = new Rect(0f, 0f, inRect.width - 20f, viewHeight);
            Widgets.BeginScrollView(inRect, ref scroll, view);
            var list = new Listing_Standard();
            list.Begin(new Rect(0f, 0f, view.width, 99999f));
            float colW = view.width;

            // ---- HUD layout ----
            Heading(list, "HUD layout");
            if (Current.ProgramState == ProgramState.Playing && list.ButtonText("Open HUD edit mode", null, 0.4f))
            {
                Find.WindowStack.TryRemove(typeof(Dialog_ModSettings));
                if (!EditMode.Active) EditMode.Toggle();
            }
            if (Current.ProgramState != ProgramState.Playing)
            {
                list.Label("Load a game to use HUD edit mode: drag parts of the screen around, scroll to resize, right-click to hide.");
            }
            list.CheckboxLabeled("HUD edit mode button in the bottom-right toolbar", ref S.showEditButton,
                "You can also give HUD edit mode a hotkey in Options > Keyboard.");
            foreach (HudElement e in Hud.Elements)
            {
                ElementLayout l = S.Layout(e.key);
                Rect row = list.GetRect(24f);
                bool shown = !l.hidden;
                Widgets.CheckboxLabeled(row.LeftPart(0.45f), "  " + e.label, ref shown);
                l.hidden = !shown;
                string state = l.offset == Vector2.zero ? "in place" : "moved " + Mathf.RoundToInt(l.offset.x) + ", " + Mathf.RoundToInt(l.offset.y);
                if (e.scalable && !Mathf.Approximately(l.scale, 1f)) state += ", " + l.scale.ToStringPercent();
                Widgets.Label(new Rect(row.x + row.width * 0.48f, row.y, row.width * 0.32f, row.height), state);
                if (!l.IsDefault && Widgets.ButtonText(new Rect(row.xMax - 90f, row.y, 90f, row.height), "Reset"))
                {
                    l.offset = Vector2.zero;
                    l.scale = 1f;
                    l.hidden = false;
                }
            }

            // ---- Main tab bar ----
            Heading(list, "Main tab buttons");
            list.CheckboxLabeled("Arrange the main tab buttons myself", ref S.customTabs,
                "Reorder the buttons along the bottom, move some to a bar along the top, or hide ones you never use. Hidden buttons still open with their hotkeys.");
            if (S.customTabs)
            {
                list.CheckboxLabeled("  Move the colonist bar, resources and messages down when the top bar is used", ref S.shiftForTopBar);
                List<TabEntry> entries = TabBar.Entries();
                for (int i = 0; i < entries.Count; i++)
                {
                    TabEntry t = entries[i];
                    MainButtonDef def = DefDatabase<MainButtonDef>.GetNamedSilentFail(t.defName);
                    if (def == null) continue;
                    Rect row = list.GetRect(26f);
                    if (i % 2 == 0) Widgets.DrawLightHighlight(row);
                    Widgets.Label(new Rect(row.x + 6f, row.y + 2f, 200f, row.height), def.LabelCap);
                    float x = row.x + 210f;
                    if (i > 0 && Widgets.ButtonText(new Rect(x, row.y, 30f, row.height), "▲"))
                    {
                        entries.RemoveAt(i);
                        entries.Insert(i - 1, t);
                    }
                    if (i < entries.Count - 1 && Widgets.ButtonText(new Rect(x + 32f, row.y, 30f, row.height), "▼"))
                    {
                        entries.RemoveAt(i);
                        entries.Insert(i + 1, t);
                    }
                    x += 74f;
                    foreach (TabPlace p in new[] { TabPlace.Bottom, TabPlace.Top, TabPlace.Hidden })
                    {
                        if (p == TabPlace.Hidden && !TabBar.CanHide(t.defName)) continue;
                        Rect b = new Rect(x, row.y, 80f, row.height);
                        if (t.place == p) Widgets.DrawBoxSolid(b, new Color(0.3f, 0.5f, 0.7f, 0.5f));
                        if (Widgets.ButtonText(b, p.ToString(), t.place != p)) t.place = p;
                        x += 84f;
                    }
                }
                if (list.ButtonText("Back to the vanilla order", null, 0.4f)) S.tabs.Clear();
            }

            // ---- Sky dial ----
            Heading(list, "Sky dial");
            list.CheckboxLabeled("Sky dial: day and night, weather, temperature and date in one place", ref S.skyDial,
                "A round picture of the sky: the sun and moon move across it through the day, with stars at night and a weather picture (cloud, rain, storm, snow, fog, heat, cold). Temperature, time and date sit underneath; hover for details. Move or resize it in HUD edit mode.");
            if (S.skyDial)
            {
                list.CheckboxLabeled("  Hide the separate weather, temperature and date readouts", ref S.skyDialHidesReadouts);
            }

            // ---- Readouts ----
            Heading(list, "Bottom-right readouts");
            list.CheckboxLabeled("Overlay and zone toggles (and this mod's buttons)", ref S.showPlaySettings,
                "With this off, use the HUD edit mode hotkey or Mod Settings to get back here.");
            list.CheckboxLabeled("Time speed buttons", ref S.showTimeControls);
            list.CheckboxLabeled("Date", ref S.showDate);
            list.CheckboxLabeled("Weather", ref S.showWeather);
            list.CheckboxLabeled("Temperature", ref S.showTemperature);
            list.CheckboxLabeled("Game conditions (heat wave, eclipse...)", ref S.showConditions);

            // ---- Colour theme ----
            Heading(list, "Colour theme");
            list.CheckboxLabeled("Use my own look for windows, the tab bar and HUD panels", ref S.themeEnabled,
                "Turn this on to use the styles below. Off = the game's own look.");
            if (S.themeEnabled)
            {
                Theme.EnsureColours();
                list.Label("Presets (each sets every style below; adjust from there):");
                Rect presets = list.GetRect(28f);
                float px = presets.x;
                foreach (Theme.Preset p in Theme.Presets)
                {
                    float w = Text.CalcSize(p.name).x + 16f;
                    if (px + w > presets.xMax)
                    {
                        presets = list.GetRect(28f);
                        px = presets.x;
                    }
                    if (Widgets.ButtonText(new Rect(px, presets.y, w, presets.height), p.name)) p.apply();
                    px += w + 4f;
                }
                list.Gap(6f);
                StyleEditor(list, "Windows", S.windowStyle, ref openStyle, 0);
                StyleEditor(list, "Panel sections inside windows", S.sectionStyle, ref openStyle, 1);
                list.CheckboxLabeled("Style the main tab buttons (bottom bar)", ref S.tabColours);
                if (S.tabColours)
                {
                    StyleEditor(list, "Main tab buttons", S.tabStyle, ref openStyle, 2);
                    if (openStyle == 2)
                    {
                        ColourRow(list, "    Under the mouse", ref S.tabHover);
                        ColourRow(list, "    Open tab", ref S.tabActive);
                        ColourRow(list, "    Text", ref S.tabText);
                    }
                }
                StyleEditor(list, "HUD panels (pawn HUD, body health, sky dial)", S.hudStyle, ref openStyle, 3);
                ColourRow(list, "Mouse-over highlight", ref S.highlight);
            }

            // ---- Pawn info ----
            Heading(list, "Pawn info");
            list.CheckboxLabeled("Pawn HUD beside the inspect pane", ref S.pawnHud,
                "Health, needs, warnings (bleeding, needs tending, mental break risk), current job, schedule, outfit, area and skills for the selected pawn. Move it in HUD edit mode.");
            if (S.pawnHud) list.CheckboxLabeled("  Show skills", ref S.pawnHudSkills);
            list.CheckboxLabeled("Body health picture beside the Health tab", ref S.bodyHealth,
                "Head, torso, arms and legs coloured by damage, flashing where bleeding; hover a part for its injuries.");

            // ---- Menus ----
            Heading(list, "Menus");
            list.CheckboxLabeled("Architect search shows matches from every category", ref S.architectAllResults);
            list.CheckboxLabeled("Type to search as soon as the architect menu opens", ref S.architectFocusSearch,
                "The search box takes the keyboard when you open the architect menu. Camera keys won't move the map until you click away.");
            list.CheckboxLabeled("Material counts in the build material menu", ref S.materialCounts,
                "Shows how much of each material you have, and how much the building needs.");
            list.CheckboxLabeled("Quality colours in trade and transfer lists", ref S.qualityColours);
            if (S.qualityColours)
            {
                list.CheckboxLabeled("  Edit quality colours", ref showQualityColours);
                if (showQualityColours)
                {
                    List<Color> cols = QualityColours.List;
                    for (int i = 0; i < cols.Count; i++)
                    {
                        Color c = cols[i];
                        ColourRow(list, "  " + QualityNames[i], ref c);
                        cols[i] = c;
                    }
                    if (list.ButtonText("Default quality colours", null, 0.4f)) S.qualityColourList = null;
                }
            }

            // ---- Extras ----
            Heading(list, "Schedule and wealth");
            list.CheckboxLabeled("Day/night bar and time arrow on the Schedule tab", ref S.scheduleTimeBar);
            list.CheckboxLabeled("Current-time line through each pawn's schedule", ref S.scheduleTimeLine);
            list.CheckboxLabeled("Wealth button (silver) in the bottom-right toolbar", ref S.wealthButton,
                "Opens a breakdown of your colony's wealth by items, buildings, floors and pawns.");
            list.CheckboxLabeled("Wealth breakdown counts like raids do (buildings and floors at half)", ref S.wealthRaidPoints);

            viewHeight = list.CurHeight + 20f;
            list.End();
            Widgets.EndScrollView();
        }

        private static void Heading(Listing_Standard list, string text)
        {
            list.Gap(10f);
            Text.Font = GameFont.Medium;
            list.Label(text);
            Text.Font = GameFont.Small;
            list.GapLine(4f);
        }

        private static int openStyle = -1;

        private static readonly string[] ShadeNames = { "Flat", "Gradient down", "Gradient up", "Gradient across", "Bevel", "Glass", "Inner shadow" };

        // One surface: a preview you click to open its editor, then shading choices, colours and border.
        private static void StyleEditor(Listing_Standard list, string label, SurfaceStyle st, ref int open, int id)
        {
            Rect row = list.GetRect(34f);
            Rect preview = new Rect(row.x, row.y + 2f, 120f, 30f);
            st.Draw(preview);
            GUI.color = Color.white;
            Widgets.Label(new Rect(row.x + 130f, row.y + 6f, row.width - 240f, 24f), label + " — " + ShadeNames[(int)st.shade]);
            if (Widgets.ButtonText(new Rect(row.xMax - 100f, row.y + 2f, 100f, 28f), open == id ? "Close" : "Edit"))
            {
                open = open == id ? -1 : id;
            }
            if (open != id) return;

            Rect shades = list.GetRect(28f);
            float x = shades.x + 10f;
            for (int i = 0; i < ShadeNames.Length; i++)
            {
                float w = Text.CalcSize(ShadeNames[i]).x + 14f;
                if (x + w > shades.xMax)
                {
                    shades = list.GetRect(28f);
                    x = shades.x + 10f;
                }
                Rect b = new Rect(x, shades.y, w, 26f);
                if ((int)st.shade == i) Widgets.DrawBoxSolid(b, new Color(0.3f, 0.5f, 0.7f, 0.5f));
                if (Widgets.ButtonText(b, ShadeNames[i], (int)st.shade != i)) st.shade = (Shade)i;
                x += w + 4f;
            }
            ColourRow(list, st.UsesSecondColour ? "    First colour" : "    Colour", ref st.a);
            if (st.UsesSecondColour) ColourRow(list, "    Second colour", ref st.b);
            ColourRow(list, "    Border", ref st.border);
            Rect bw = list.GetRect(24f);
            Widgets.Label(new Rect(bw.x, bw.y, 170f, bw.height), "    Border width: " + Mathf.RoundToInt(st.borderWidth));
            st.borderWidth = Mathf.Round(Widgets.HorizontalSlider(new Rect(bw.x + 220f, bw.y + 6f, 200f, 14f), st.borderWidth, 0f, 4f));
            list.Gap(6f);
        }

        private static void ColourRow(Listing_Standard list, string label, ref Color c)
        {
            Rect row = list.GetRect(24f);
            Widgets.Label(new Rect(row.x, row.y, 170f, row.height), label);
            Rect swatch = new Rect(row.x + 172f, row.y + 2f, 40f, 20f);
            Widgets.DrawBoxSolid(swatch, c);
            Widgets.DrawBox(swatch);
            float x = row.x + 220f;
            float w = (row.width - 220f) / 4f - 6f;
            string[] names = { "R", "G", "B", "A" };
            float[] v = { c.r, c.g, c.b, c.a };
            for (int i = 0; i < 4; i++)
            {
                Widgets.Label(new Rect(x, row.y, 14f, row.height), names[i]);
                v[i] = Widgets.HorizontalSlider(new Rect(x + 14f, row.y + 6f, w - 14f, 14f), v[i], 0f, 1f, roundTo: 0.01f);
                x += w + 6f;
            }
            c = new Color(v[0], v[1], v[2], v[3]);
        }
    }
}
