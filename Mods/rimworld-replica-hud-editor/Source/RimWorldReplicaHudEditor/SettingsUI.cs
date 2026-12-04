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
            list.CheckboxLabeled("Use my own window and panel colours", ref S.themeEnabled);
            if (S.themeEnabled)
            {
                Theme.EnsureColours();
                Rect presets = list.GetRect(28f);
                float px = presets.x;
                foreach (Theme.Preset p in Theme.Presets)
                {
                    float w = Text.CalcSize(p.name).x + 20f;
                    Rect b = new Rect(px, presets.y, w, presets.height);
                    if (Widgets.ButtonText(b, p.name)) Theme.ApplyPreset(p);
                    px += w + 4f;
                }
                ColourRow(list, "Window background", ref S.windowFill);
                ColourRow(list, "Window border", ref S.windowBorder);
                ColourRow(list, "Panel sections", ref S.sectionFill);
                ColourRow(list, "Panel section borders", ref S.sectionBorder);
                ColourRow(list, "Mouse-over highlight", ref S.highlight);
                list.Gap(6f);
                list.CheckboxLabeled("Colour the main tab buttons too", ref S.tabColours,
                    "Draws the bottom (and top) tab buttons as flat panels in these colours instead of the game's dark buttons. Presets set these to match.");
                if (S.tabColours)
                {
                    ColourRow(list, "  Tab button", ref S.tabFill);
                    ColourRow(list, "  Tab under the mouse", ref S.tabHover);
                    ColourRow(list, "  Open tab", ref S.tabActive);
                    ColourRow(list, "  Tab borders", ref S.tabBorder);
                    ColourRow(list, "  Tab text", ref S.tabText);
                }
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
