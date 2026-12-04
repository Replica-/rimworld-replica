using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace RimWorldReplica
{
    // The Mod Settings page: icon tabs and buttons on the left, a live preview on the right.
    public static class SettingsUI
    {
        private enum Tab { Bar, Framing, Parts, Needs, Mood, WorkLight, Weapon, Markers }

        public static void OpenMarkers()
        {
            tab = Tab.Markers;
            scroll = Vector2.zero;
            Find.WindowStack.Add(new Dialog_ModSettings(RimWorldReplicaMod.Instance));
        }

        private static Tab tab = Tab.Bar;
        private static PawnKind framingKind = PawnKind.Colonist;
        private static Vector2 scroll;
        private static float contentHeight = 600f;
        private static int previewIndex;
        private static int sampleMood = (int)MoodLevel.Content;

        private static readonly Color OnColour = new Color(0.35f, 0.75f, 0.45f);
        private static readonly Color TileBg = new Color(0.12f, 0.12f, 0.12f, 0.8f);
        private static readonly Color TileBgOn = new Color(0.18f, 0.30f, 0.20f, 0.9f);

        private static ReplicaSettings S => RimWorldReplicaMod.Settings;

        public static void Draw(Rect inRect)
        {
            const float previewWidth = 270f;
            const float tabHeight = 62f;

            DrawTabs(new Rect(inRect.x, inRect.y, inRect.width, tabHeight));

            Rect body = new Rect(inRect.x, inRect.y + tabHeight + 8f, inRect.width - previewWidth - 12f, inRect.height - tabHeight - 8f);
            Rect preview = new Rect(body.xMax + 12f, body.y, previewWidth, body.height);

            Rect view = new Rect(0f, 0f, body.width - 16f, contentHeight);
            Widgets.BeginScrollView(body, ref scroll, view);
            var y = new Cursor(view);
            switch (tab)
            {
                case Tab.Bar: BarTab(y); break;
                case Tab.Framing: FramingTab(y); break;
                case Tab.Parts: PartsTab(y); break;
                case Tab.Needs: NeedsTab(y); break;
                case Tab.Mood: MoodTab(y); break;
                case Tab.WorkLight: WorkLightTab(y); break;
                case Tab.Weapon: WeaponTab(y); break;
                case Tab.Markers: MarkersTab(y); MarkerComponent.Version++; break;
            }
            contentHeight = Mathf.Max(y.Y + 10f, body.height);
            Widgets.EndScrollView();

            DrawPreview(preview);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        // ================= Tabs =================

        private static void DrawTabs(Rect rect)
        {
            var tabs = new (Tab tab, Texture2D icon, string label)[]
            {
                (Tab.Bar, Icons.Bar, "Bar"),
                (Tab.Framing, Icons.Stats, "Framing"),
                (Tab.Parts, Icons.Label, "Parts"),
                (Tab.Needs, Icons.Food, "Need bars"),
                (Tab.Mood, Icons.Mood, "Mood colours"),
                (Tab.WorkLight, Icons.Lamp, "Work & light"),
                (Tab.Weapon, Icons.Thing("Gun_AssaultRifle", "UI/Commands/Attack"), "Weapon"),
                (Tab.Markers, Icons.Tex("UI/Icons/ColonistBar/Inspired"), "Markers"),
            };
            float w = Mathf.Min(110f, (rect.width - (tabs.Length - 1) * 6f) / tabs.Length);
            for (int i = 0; i < tabs.Length; i++)
            {
                Rect r = new Rect(rect.x + i * (w + 6f), rect.y, w, rect.height);
                if (Tile(r, tabs[i].icon, tabs[i].label, tab == tabs[i].tab, null))
                {
                    tab = tabs[i].tab;
                    scroll = Vector2.zero;
                }
            }
        }

        private static void BarTab(Cursor y)
        {
            y.Header("Portrait size");
            int sizeMode = Segmented(y.Row(30f), new[] { "Automatic", "Custom size" }, S.portraitSize > 0f ? 1 : 0);
            if (sizeMode == 0)
            {
                S.portraitSize = 0f;
                y.Note("The bar shrinks portraits as needed to fit everyone in.");
            }
            else
            {
                if (S.portraitSize <= 0f) S.portraitSize = 1f;
                S.portraitSize = Mathf.Round(Slider(y, "Size", S.portraitSize, 0.3f, 2f, Mathf.RoundToInt(S.portraitSize * 100f) + "%") * 20f) / 20f;
            }

            y.Header("Colonist rows and columns");
            S.colonistColumns = Mathf.RoundToInt(Slider(y, "Portraits per row", S.colonistColumns, 0f, 40f,
                S.colonistColumns == 0 ? "auto (fit screen)" : S.colonistColumns.ToString()));
            if (S.portraitSize <= 0f)
            {
                S.colonistRows = Mathf.RoundToInt(Slider(y, "Maximum rows", S.colonistRows, 0f, 10f,
                    S.colonistRows == 0 ? "auto" : S.colonistRows.ToString()));
                y.Note("Portraits shrink until everyone fits in this many rows. Colonists are never hidden.");
            }
            else
            {
                y.Note("With a custom size, the bar uses as many rows as it needs. Set size to Automatic to limit rows.");
            }
            y.Note("When size, portraits per row and rows are all automatic, the game's own layout is used. These settings also apply to mechs and animals placed next to colonists; the size applies to the row below too.");

            y.Header("Who appears on the colonist bar");
            ToggleRow(y,
                (Icons.Mech, "Mechs", () => S.showMechs, v => S.showMechs = v, "Show your colony mechs on the colonist bar."),
                (Icons.Animal, "Animals", () => S.showAnimals, v => S.showAnimals = v, "Show your tame animals on the colonist bar."),
                (Icons.Label, "Named only", () => S.onlyNamedAnimals, v => S.onlyNamedAnimals = v, "Only show animals with a name (pets and trained animals). Hides unnamed livestock."));

            y.Header("Where they go");
            int side = Segmented(y.Row(30f), new[] { "Next to colonists", "Row below colonists" }, S.showBelow ? 1 : 0);
            S.showBelow = side == 1;
            if (S.showBelow)
            {
                S.belowColumns = Mathf.RoundToInt(Slider(y, "Portraits per row", S.belowColumns, 0f, 30f,
                    S.belowColumns == 0 ? "auto (fit screen)" : S.belowColumns.ToString()));
                S.belowRows = Mathf.RoundToInt(Slider(y, "Maximum rows", S.belowRows, 0f, 10f,
                    S.belowRows == 0 ? "no limit" : S.belowRows.ToString()));
                y.Note("Pawns that don't fit within the maximum rows are not shown.");
            }
        }

        private static void FramingTab(Cursor y)
        {
            y.Header("Portrait framing");
            int k = Segmented(y.Row(30f), new[] { "Colonists", "Animals", "Mechs" }, (int)framingKind);
            if (k != (int)framingKind)
            {
                framingKind = (PawnKind)k;
                JumpPreviewToKind(framingKind);
            }
            Framing f = S.FramingFor(framingKind);

            f.zoom = Slider(y, "Zoom", f.zoom, 0.5f, 3f, f.zoom.ToString("0.00") + "x");
            f.offsetZ = Slider(y, "Move up / down", f.offsetZ, -1f, 1.5f, f.offsetZ.ToString("0.00"));
            f.offsetX = Slider(y, "Move left / right", f.offsetX, -1f, 1f, f.offsetX.ToString("0.00"));

            y.Label("Facing");
            // Rot4 index: 0 north, 1 east, 2 south, 3 west. Shown in a friendlier order.
            int[] order = { 2, 1, 3, 0 };
            int pick = Array.IndexOf(order, f.facing);
            pick = Segmented(y.Row(30f), new[] { "Front", "Right", "Left", "Back" }, pick < 0 ? 0 : pick);
            f.facing = order[pick];

            if (framingKind == PawnKind.Colonist)
            {
                ToggleRow(y,
                    (Icons.Helmet, "Headgear", () => f.headgear, v => f.headgear = v, "Draw hats and helmets on portraits."),
                    (Icons.Shirt, "Clothes", () => f.clothes, v => f.clothes = v, "Draw clothes on portraits."));
            }

            y.Gap();
            if (Widgets.ButtonText(y.Row(30f).LeftPartPixels(220f), "Reset " + KindName(framingKind).ToLower() + " framing"))
            {
                f.CopyFrom(Framing.DefaultFor(framingKind));
            }
        }

        private static void PartsTab(Cursor y)
        {
            y.Header("Parts of the portrait");
            ToggleRow(y,
                (Icons.Label, "Name", () => S.showLabel, v => S.showLabel = v, "Name under the portrait."),
                (Icons.Idle, "Status icons", () => S.showStatusIcons, v => S.showStatusIcons = v, "Sleeping, idle, attacking, mental state and similar icons."),
                (Icons.MoodBreak, "Mood glow", () => S.showMoodGlow, v => S.showMoodGlow = v, "The game's coloured edge and glow when a pawn is close to a mental break."));
            S.backgroundOpacity = Slider(y, "Portrait background", S.backgroundOpacity, 0f, 1f, Mathf.RoundToInt(S.backgroundOpacity * 100f) + "%");
            y.Note("The square tile behind each portrait.");

            y.Header("Group frame");
            y.Note("The grey box around each group of portraits (shown when there's more than one group, e.g. mechs and animals, or several maps).");
            S.groupFrameOpacity = Slider(y, "Opacity", S.groupFrameOpacity, 0f, 1f, Mathf.RoundToInt(S.groupFrameOpacity * 100f) + "%");
            Rect colourRow = y.Row(28f);
            Widgets.Label(colourRow.LeftPartPixels(150f), "Colour");
            Swatch(new Rect(colourRow.x + 155f, colourRow.y + 2f, 60f, 24f), S.groupFrameColour, "Group frame colour", c => S.groupFrameColour = c);
            if (Widgets.ButtonText(new Rect(colourRow.x + 225f, colourRow.y, 140f, 28f), "Reset frame"))
            {
                S.groupFrameOpacity = 0.4f;
                S.groupFrameColour = new Color(0.5f, 0.5f, 0.5f);
            }
        }

        private static void NeedsTab(Cursor y)
        {
            y.Header("Need bars on the portrait");
            y.Note("Click a tile to turn a bar on or off. Click its colour to change it.");
            var icons = new[] { Icons.Mood, Icons.Food, Icons.Rest, Icons.Energy, Icons.Joy, Icons.Medicine };
            var names = new[] { "Mood", "Food", "Rest", "Energy (mechs)", "Recreation", "Health" };
            Rect row = y.Row(96f);
            float w = 86f;
            for (int i = 0; i < icons.Length; i++)
            {
                int bar = i;
                Rect tile = new Rect(row.x + i * (w + 6f), row.y, w, 68f);
                if (Tile(tile, icons[i], names[i], S.barOn[i], "Show the " + names[i].ToLower() + " bar."))
                {
                    S.barOn[i] = !S.barOn[i];
                }
                Rect swatch = new Rect(tile.x, tile.yMax + 4f, w, 20f);
                if (bar == (int)NeedBar.Mood && S.moodBarUsesMoodColours)
                {
                    Widgets.DrawBoxSolid(swatch, S.moodColor[sampleMood]);
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    Widgets.Label(swatch, "mood colours");
                    Text.Anchor = TextAnchor.UpperLeft;
                    Text.Font = GameFont.Small;
                }
                else
                {
                    Swatch(swatch, S.barColor[bar], names[i] + " bar colour", c => S.barColor[bar] = c);
                }
            }
            y.Gap();

            y.Label("Bar position");
            S.barsOutside = Segmented(y.Row(30f), new[] { "Inside the portrait", "Outside the portrait" }, S.barsOutside ? 1 : 0) == 1;
            S.barSide = (BarSide)Segmented(y.Row(30f), new[] { "Left", "Right", "Bottom", "Top" }, (int)S.barSide);
            if (S.barsOutside)
            {
                y.Note("Outside bars sit in the gap between portraits (left/right), under the name (bottom) or above the tile (top). Thick bars or many bars may touch the next portrait.");
            }
            S.barThickness = Mathf.Round(Slider(y, "Thickness", S.barThickness, 1f, 10f, S.barThickness.ToString("0") + " px"));
            S.barOpacity = Slider(y, "Opacity", S.barOpacity, 0.1f, 1f, Mathf.RoundToInt(S.barOpacity * 100f) + "%");
            ToggleRow(y, (Icons.Mood, "Mood bar uses mood colours", () => S.moodBarUsesMoodColours, v => S.moodBarUsesMoodColours = v,
                "Colour the mood bar by mood level (see the Mood colours tab) instead of one fixed colour."));
        }

        private static void MoodTab(Cursor y)
        {
            y.Header("Colour-coded mood");
            ToggleRow(y, (Icons.Mood, "Colour the mood fill", () => S.colourMood, v => S.colourMood = v,
                "Colour the mood level behind the portrait by how close the pawn is to a mental break."));
            S.moodFillOpacity = Slider(y, "Fill strength", S.moodFillOpacity, 0.1f, 1f, Mathf.RoundToInt(S.moodFillOpacity * 100f) + "%");
            S.happyAbove = Slider(y, "Happy above", S.happyAbove, 0.4f, 1f, Mathf.RoundToInt(S.happyAbove * 100f) + "% mood");

            y.Gap();
            y.Label("Colours (click to change, click the eye to preview it)");
            var names = new[] { "Extreme break risk", "Major break risk", "Minor break risk", "Content", "Happy" };
            for (int i = names.Length - 1; i >= 0; i--)
            {
                int level = i;
                Rect r = y.Row(28f);
                Rect eye = r.LeftPartPixels(28f);
                if (Widgets.ButtonImage(eye.ContractedBy(4f), Icons.Tex("UI/Buttons/ShowZones"),
                        sampleMood == level ? OnColour : Color.white, GenUI.MouseoverColor, true, "Preview this mood level"))
                {
                    sampleMood = level;
                }
                Swatch(new Rect(eye.xMax + 6f, r.y + 2f, 60f, r.height - 4f), S.moodColor[level], names[i], c => S.moodColor[level] = c);
                Widgets.Label(new Rect(eye.xMax + 76f, r.y + 3f, 300f, r.height), names[i]);
            }
            y.Note("The real pawn previews use each pawn's actual mood. The eye picks the mood shown when no game is loaded.");
        }

        private static void WorkLightTab(Cursor y)
        {
            y.Header("What they're working on");
            ToggleRow(y,
                (Icons.Work, "Work item", () => S.showWorkTarget, v => S.showWorkTarget = v, "Show the item a pawn is carrying or working on."),
                (Icons.Split, "Split portrait", () => S.splitWithTargetPawn, v => S.splitWithTargetPawn = v, "When working on another pawn (doctoring, hauling, hunting...), split the portrait to show both."));
            if (S.showWorkTarget)
            {
                y.Label("Item corner");
                S.workTargetCorner = (Corner)Segmented(y.Row(30f), new[] { "Top left", "Top right", "Bottom left", "Bottom right" }, (int)S.workTargetCorner);
                S.workTargetSize = Slider(y, "Item size", S.workTargetSize, 0.2f, 0.8f, Mathf.RoundToInt(S.workTargetSize * 100f) + "%");
            }

            y.Header("Lighting");
            ToggleRow(y, (Icons.Lamp, "Darken in the dark", () => S.darkenInDarkness, v => S.darkenInDarkness = v,
                "Make the portrait darker when the pawn is standing somewhere dark."));
            if (S.darkenInDarkness)
            {
                S.darknessStrength = Slider(y, "Darkening", S.darknessStrength, 0.1f, 1f, Mathf.RoundToInt(S.darknessStrength * 100f) + "%");
            }
        }

        private static void WeaponTab(Cursor y)
        {
            y.Header("Weapon icon");
            y.Label("When to show it");
            S.weaponShow = (WeaponShow)Segmented(y.Row(30f), new[] { "Game setting", "Never", "When drafted", "Always" }, (int)S.weaponShow);
            if (S.weaponShow == WeaponShow.GameSetting)
            {
                y.Note("Follows the game's own option (Options > Interface > \"Show weapons under portraits\").");
            }
            if (S.weaponShow == WeaponShow.Never) return;

            y.Label("Position: click a spot");
            S.weaponPlace = WeaponPlacePicker(y.Row(150f), S.weaponPlace);
            S.weaponSize = Slider(y, "Size", S.weaponSize, 0.2f, 1.2f, Mathf.RoundToInt(S.weaponSize * 100f) + "%");
            S.weaponOpacity = Slider(y, "Opacity", S.weaponOpacity, 0.1f, 1f, Mathf.RoundToInt(S.weaponOpacity * 100f) + "%");
            S.weaponOffsetX = Mathf.Round(Slider(y, "Nudge left / right", S.weaponOffsetX, -1f, 1f, Mathf.RoundToInt(S.weaponOffsetX * 100f) + "%") * 50f) / 50f;
            S.weaponOffsetY = Mathf.Round(Slider(y, "Nudge up / down", S.weaponOffsetY, -1f, 1f, Mathf.RoundToInt(S.weaponOffsetY * 100f) + "%") * 50f) / 50f;

            y.Label("Background");
            Rect bgRow = y.Row(30f);
            S.weaponBackground = (IconBackground)Segmented(bgRow.LeftPartPixels(330f), new[] { "None", "Square", "Circle" }, (int)S.weaponBackground);
            if (S.weaponBackground != IconBackground.None)
            {
                Swatch(new Rect(bgRow.x + 340f, bgRow.y + 3f, 40f, 24f), S.weaponBackgroundColour, "Weapon background colour",
                    c => S.weaponBackgroundColour = new Color(c.r, c.g, c.b, S.weaponBackgroundColour.a));
                S.weaponBackgroundColour.a = Slider(y, "Background opacity", S.weaponBackgroundColour.a, 0.1f, 1f, Mathf.RoundToInt(S.weaponBackgroundColour.a * 100f) + "%");
            }

            ToggleRow(y, (Icons.Mech, "Mechs too", () => S.weaponForMechs, v => S.weaponForMechs = v, "Also show the weapon for mechs that have one."));
            if (Widgets.ButtonText(y.Row(30f).LeftPartPixels(220f), "Reset weapon icon"))
            {
                S.weaponShow = WeaponShow.GameSetting;
                S.weaponPlace = WeaponPlace.Below;
                S.weaponSize = 0.75f;
                S.weaponOpacity = 1f;
                S.weaponOffsetX = S.weaponOffsetY = 0f;
                S.weaponBackground = IconBackground.None;
                S.weaponBackgroundColour = new Color(0.1f, 0.1f, 0.1f, 0.7f);
                S.weaponForMechs = true;
            }
        }

        private static WeaponPlace WeaponPlacePicker(Rect area, WeaponPlace current)
        {
            Rect tile = new Rect(area.x + 60f, area.y + 26f, 80f, 80f);
            GUI.DrawTexture(tile, ColonistBar.BGTex);
            GUI.color = new Color(1f, 1f, 1f, 0.3f);
            Widgets.DrawBox(tile);
            GUI.DrawTexture(tile.ContractedBy(18f), Icons.Tex("UI/Icons/ColonistBar/Idle"), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            float l = tile.x + 12f, cx = tile.center.x, r = tile.xMax - 12f;
            float t = tile.y + 12f, cy = tile.center.y, b = tile.yMax - 12f;
            var spots = new (WeaponPlace place, Vector2 at, string name)[]
            {
                (WeaponPlace.Below, new Vector2(cx, tile.yMax + 24f), "Below the portrait (the game's spot)"),
                (WeaponPlace.Above, new Vector2(cx, tile.y - 16f), "Above the portrait"),
                (WeaponPlace.OutsideLeft, new Vector2(tile.x - 20f, cy), "Outside, left"),
                (WeaponPlace.OutsideRight, new Vector2(tile.xMax + 20f, cy), "Outside, right"),
                (WeaponPlace.TopLeft, new Vector2(l, t), "Top left"),
                (WeaponPlace.TopRight, new Vector2(r, t), "Top right"),
                (WeaponPlace.BottomLeft, new Vector2(l, b), "Bottom left"),
                (WeaponPlace.BottomRight, new Vector2(r, b), "Bottom right"),
                (WeaponPlace.Centre, new Vector2(cx, cy), "Centre"),
            };
            current = Spots(spots, current, out string name);
            DrawPickedName(area, tile.xMax + 50f, name);
            return current;
        }

        private static void MarkersTab(Cursor y)
        {
            y.Header("Where markers show");
            ToggleRow(y,
                (Icons.Bar, "On portraits", () => S.markersOnPortraits, v => S.markersOnPortraits = v, "Show markers on colonist-bar portraits."),
                (Icons.Animal, "Over pawns", () => S.markersOnPawns, v => S.markersOnPawns = v, "Show markers above the pawn on the map."),
                (Icons.Caravan, "Caravan & shuttle", () => S.markersOnCaravan, v => S.markersOnCaravan = v, "Show markers on each pawn's row in the Form Caravan screen and the Set to load window (shuttles and transport pods)."));
            ToggleRow(y,
                (Icons.Stats, "Sort caravan by markers", () => S.caravanSortByMarkers, v => S.caravanSortByMarkers = v,
                    "When the Form Caravan screen or a Set to load window opens, sort its pawns by marker: pawns with the marker highest in your list first, pawns without markers last. You can still pick another sort there, and \"Markers\" is in every sort menu."));
            if (S.markersOnPortraits)
            {
                y.Label("On the portrait: click a spot");
                S.portraitMarkerPlace = PortraitPlacePicker(y.Row(150f), S.portraitMarkerPlace);
                S.portraitMarkerVertical = Segmented(y.Row(28f), new[] { "Side by side", "Stacked" }, S.portraitMarkerVertical ? 1 : 0) == 1;
                S.portraitMarkerSize = Slider(y, "Portrait marker size", S.portraitMarkerSize, 0.15f, 0.6f, Mathf.RoundToInt(S.portraitMarkerSize * 100f) + "%");
                S.portraitMarkerMax = Mathf.RoundToInt(Slider(y, "Most per portrait", S.portraitMarkerMax, 1f, 6f, S.portraitMarkerMax.ToString()));
                S.portraitMarkerOffsetX = Mathf.Round(Slider(y, "Nudge left / right", S.portraitMarkerOffsetX, -1f, 1f, Mathf.RoundToInt(S.portraitMarkerOffsetX * 100f) + "%") * 50f) / 50f;
                S.portraitMarkerOffsetY = Mathf.Round(Slider(y, "Nudge up / down", S.portraitMarkerOffsetY, -1f, 1f, Mathf.RoundToInt(S.portraitMarkerOffsetY * 100f) + "%") * 50f) / 50f;
            }
            if (S.markersOnPawns)
            {
                y.Label("On the map: click a spot around the pawn");
                S.pawnMarkerPlace = PawnPlacePicker(y.Row(130f), S.pawnMarkerPlace);
                S.pawnMarkerVertical = Segmented(y.Row(28f), new[] { "Side by side", "Stacked" }, S.pawnMarkerVertical ? 1 : 0) == 1;
                S.pawnMarkerSize = Slider(y, "Map marker size", S.pawnMarkerSize, 0.2f, 1.2f, S.pawnMarkerSize.ToString("0.00") + " tiles");
                if (S.pawnMarkerPlace != PawnMarkerPlace.OnPawn)
                {
                    S.pawnMarkerHeight = Slider(y, "Distance from pawn", S.pawnMarkerHeight, 0f, 2f, S.pawnMarkerHeight.ToString("0.00") + " tiles");
                }
            }

            // ---- Markers ----
            y.Header("Your markers");
            y.Note("Click an icon to change it, and a swatch to change its colour. Put markers on pawns with the Markers button that appears when you select one. The list order is the marker priority: higher markers show first and sort first on the caravan screen. Use the arrows to reorder.");
            Marker remove = null;
            int moveFrom = -1, moveTo = -1;
            for (int i = 0; i < S.markers.Count; i++)
            {
                Marker marker = S.markers[i];
                Rect row = y.Row(36f);
                Widgets.DrawHighlightIfMouseover(row);
                float x = row.x;

                // Priority arrows
                if (i > 0 && Widgets.ButtonImage(new Rect(x, row.y + 2f, 16f, 16f), TexButton.ReorderUp, true, "Higher priority"))
                {
                    moveFrom = i; moveTo = i - 1;
                }
                if (i < S.markers.Count - 1 && Widgets.ButtonImage(new Rect(x, row.y + 18f, 16f, 16f), TexButton.ReorderDown, true, "Lower priority"))
                {
                    moveFrom = i; moveTo = i + 1;
                }
                x += 20f;

                Rect iconRect = new Rect(x, row.y + 2f, 32f, 32f);
                MarkerDraw.DrawMarker(iconRect, marker, 1f, false);
                TooltipHandler.TipRegion(iconRect, "Change icon");
                if (Widgets.ButtonInvisible(iconRect))
                {
                    Find.WindowStack.Add(new Dialog_IconPicker(key => marker.icon = key));
                }
                x += 38f;

                marker.name = Widgets.TextField(new Rect(x, row.y + 4f, 130f, 28f), marker.name);
                x += 136f;

                Swatch(new Rect(x, row.y + 6f, 24f, 24f), marker.tint, "Icon colour", c => marker.tint = c);
                TooltipHandler.TipRegion(new Rect(x, row.y + 6f, 24f, 24f), "Icon colour (white = the icon's own colours)");
                x += 30f;

                if (SmallToggle(new Rect(x, row.y + 4f, 28f, 28f), Icons.Circle, marker.background, "Round background behind the icon"))
                    marker.background = !marker.background;
                x += 32f;
                if (marker.background)
                {
                    Swatch(new Rect(x, row.y + 6f, 24f, 24f), marker.backgroundColour, "Background colour", c => marker.backgroundColour = new Color(c.r, c.g, c.b, 0.9f));
                }
                x += 34f;

                if (SmallToggle(new Rect(x, row.y + 4f, 28f, 28f), Icons.Bar, marker.onPortrait, "Show this marker on portraits"))
                    marker.onPortrait = !marker.onPortrait;
                x += 32f;
                if (SmallToggle(new Rect(x, row.y + 4f, 28f, 28f), Icons.Animal, marker.onPawn, "Show this marker over the pawn on the map"))
                    marker.onPawn = !marker.onPawn;
                x += 32f;
                if (SmallToggle(new Rect(x, row.y + 4f, 28f, 28f), Icons.Caravan, marker.onCaravan, "Show this marker on the Form Caravan screen and Set to load windows (and use it for sorting there)"))
                    marker.onCaravan = !marker.onCaravan;
                x += 40f;

                if (Widgets.ButtonImage(new Rect(x, row.y + 8f, 20f, 20f), TexButton.Delete, true, "Delete this marker"))
                {
                    remove = marker;
                }
            }
            if (moveFrom >= 0)
            {
                Marker moved = S.markers[moveFrom];
                S.markers.RemoveAt(moveFrom);
                S.markers.Insert(moveTo, moved);
                MarkerComponent.Version++;
            }
            if (remove != null)
            {
                S.markers.Remove(remove);
                S.markerRules.RemoveAll(r => r.markerId == remove.id);
            }
            if (Widgets.ButtonText(y.Row(30f).LeftPartPixels(160f), "+ Add marker"))
            {
                S.NewMarker("New marker", Icons.LibraryKey("pin"), new Color(0.1f, 0.1f, 0.1f, 0.85f));
            }

            // ---- Rules ----
            y.Header("Rules");
            y.Note("A rule shows a marker automatically while its condition is true. Rules apply to your colonists, animals, mechs and prisoners.");
            MarkerRule removeRule = null;
            foreach (MarkerRule r in S.markerRules)
            {
                MarkerRule rule = r;
                bool hasParams = rule.NeedsValue || rule.NeedsSkill || rule.condition == RuleCondition.BreakRisk || rule.condition == RuleCondition.HasTrait;
                Rect box = y.Row(hasParams ? 70f : 36f);
                Widgets.DrawBoxSolid(box, new Color(1f, 1f, 1f, 0.04f));
                float x = box.x + 4f;
                float top = box.y + 4f;

                if (SmallToggle(new Rect(x, top, 28f, 28f), Icons.Tex("UI/Widgets/CheckOn"), rule.enabled, "Turn this rule on or off"))
                    rule.enabled = !rule.enabled;
                x += 34f;

                if (Widgets.ButtonText(new Rect(x, top, 190f, 28f), RuleCondition_Name(rule)))
                {
                    var opts = new List<FloatMenuOption>();
                    foreach (RuleCondition c in Enum.GetValues(typeof(RuleCondition)))
                    {
                        RuleCondition cond = c;
                        opts.Add(new FloatMenuOption(MarkerRule.ConditionName(cond), () => SetCondition(rule, cond)));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                x += 196f;

                if (Widgets.ButtonText(new Rect(x, top, 92f, 28f), rule.kinds == KindFilter.All ? "Everyone" : rule.kinds.ToString()))
                {
                    var opts = new List<FloatMenuOption>();
                    foreach (KindFilter k in Enum.GetValues(typeof(KindFilter)))
                    {
                        KindFilter kind = k;
                        opts.Add(new FloatMenuOption(kind == KindFilter.All ? "Everyone" : kind.ToString(), () => rule.kinds = kind));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                x += 98f;

                Widgets.Label(new Rect(x, top + 4f, 20f, 24f), "→");
                x += 20f;

                Marker target = S.MarkerById(rule.markerId);
                Rect markerButton = new Rect(x, top, 150f, 28f);
                if (Widgets.ButtonText(markerButton, ""))
                {
                    var opts = new List<FloatMenuOption>();
                    foreach (Marker m in S.markers)
                    {
                        Marker pick = m;
                        opts.Add(new FloatMenuOption(pick.name, () => rule.markerId = pick.id, pick.Texture, pick.tint));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                if (target != null)
                {
                    MarkerDraw.DrawMarker(new Rect(markerButton.x + 4f, markerButton.y + 3f, 22f, 22f), target, 1f, false);
                }
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(markerButton.x + 30f, markerButton.y, markerButton.width - 32f, markerButton.height), target?.name ?? "(choose marker)");
                Text.Anchor = TextAnchor.UpperLeft;
                x += 156f;

                if (Widgets.ButtonImage(new Rect(box.xMax - 26f, top + 4f, 20f, 20f), TexButton.Delete, true, "Delete this rule"))
                {
                    removeRule = rule;
                }

                if (hasParams)
                {
                    Rect line = new Rect(box.x + 38f, box.y + 38f, box.width - 44f, 28f);
                    RuleParams(rule, line);
                }
            }
            if (removeRule != null) S.markerRules.Remove(removeRule);

            Rect buttons = y.Row(30f);
            if (Widgets.ButtonText(buttons.LeftPartPixels(160f), "+ Add rule"))
            {
                S.markerRules.Add(new MarkerRule { markerId = S.markers.Count > 0 ? S.markers[0].id : -1 });
            }
            if (Widgets.ButtonText(new Rect(buttons.x + 170f, buttons.y, 260f, 30f), "Reset markers and rules"))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "Replace all markers and rules with the starter set? Markers you've put on pawns that no longer exist will disappear.",
                    () => S.ResetMarkers(), destructive: true));
            }
        }

        // A little portrait tile with clickable spots inside and around it.
        private static MarkerPlace PortraitPlacePicker(Rect area, MarkerPlace current)
        {
            Rect tile = new Rect(area.x + 60f, area.y + 32f, 86f, 86f);
            GUI.DrawTexture(tile, ColonistBar.BGTex);
            GUI.color = new Color(1f, 1f, 1f, 0.3f);
            Widgets.DrawBox(tile);
            GUI.DrawTexture(tile.ContractedBy(18f), Icons.Tex("UI/Icons/ColonistBar/Idle"), ScaleMode.ScaleToFit);
            GUI.color = Color.white;

            float l = tile.x + 12f, cx = tile.center.x, r = tile.xMax - 12f;
            float t = tile.y + 12f, cy = tile.center.y, b = tile.yMax - 12f;
            var spots = new (MarkerPlace place, Vector2 at, string name)[]
            {
                (MarkerPlace.TopLeft, new Vector2(l, t), "Top left"),
                (MarkerPlace.TopCentre, new Vector2(cx, t), "Top centre"),
                (MarkerPlace.TopRight, new Vector2(r, t), "Top right"),
                (MarkerPlace.LeftMiddle, new Vector2(l, cy), "Left middle"),
                (MarkerPlace.Centre, new Vector2(cx, cy), "Centre"),
                (MarkerPlace.RightMiddle, new Vector2(r, cy), "Right middle"),
                (MarkerPlace.BottomLeft, new Vector2(l, b), "Bottom left"),
                (MarkerPlace.BottomCentre, new Vector2(cx, b), "Bottom centre"),
                (MarkerPlace.BottomRight, new Vector2(r, b), "Bottom right"),
                (MarkerPlace.AboveTile, new Vector2(cx, tile.y - 18f), "Above the portrait"),
                (MarkerPlace.BelowTile, new Vector2(cx, tile.yMax + 18f), "Below the portrait (under the name)"),
                (MarkerPlace.OutsideLeft, new Vector2(tile.x - 20f, t), "Outside, left"),
                (MarkerPlace.OutsideRight, new Vector2(tile.xMax + 20f, t), "Outside, right"),
            };
            current = Spots(spots, current, out string currentName);
            DrawPickedName(area, tile.xMax + 50f, currentName);
            return current;
        }

        // A pawn with clickable spots around it.
        private static PawnMarkerPlace PawnPlacePicker(Rect area, PawnMarkerPlace current)
        {
            Vector2 c = new Vector2(area.x + 103f, area.center.y);
            Rect pawn = new Rect(c.x - 22f, c.y - 22f, 44f, 44f);
            GUI.color = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            GUI.DrawTexture(pawn, Icons.Circle);
            GUI.color = Color.white;
            GUI.DrawTexture(pawn.ContractedBy(8f), Icons.Animal, ScaleMode.ScaleToFit);
            const float d = 44f, dd = 34f;
            var spots = new (PawnMarkerPlace place, Vector2 at, string name)[]
            {
                (PawnMarkerPlace.Above, c + new Vector2(0f, -d), "Above"),
                (PawnMarkerPlace.Below, c + new Vector2(0f, d), "Below"),
                (PawnMarkerPlace.Left, c + new Vector2(-d, 0f), "Left"),
                (PawnMarkerPlace.Right, c + new Vector2(d, 0f), "Right"),
                (PawnMarkerPlace.AboveLeft, c + new Vector2(-dd, -dd), "Above left"),
                (PawnMarkerPlace.AboveRight, c + new Vector2(dd, -dd), "Above right"),
                (PawnMarkerPlace.BelowLeft, c + new Vector2(-dd, dd), "Below left"),
                (PawnMarkerPlace.BelowRight, c + new Vector2(dd, dd), "Below right"),
                (PawnMarkerPlace.OnPawn, c, "On the pawn"),
            };
            current = Spots(spots, current, out string currentName);
            DrawPickedName(area, c.x + 80f, currentName);
            return current;
        }

        private static T Spots<T>((T place, Vector2 at, string name)[] spots, T current, out string currentName)
        {
            currentName = "";
            T picked = current;
            foreach (var s in spots)
            {
                bool on = Equals(s.place, current);
                if (on) currentName = s.name;
                Rect r = new Rect(s.at.x - 9f, s.at.y - 9f, 18f, 18f);
                Widgets.DrawBoxSolid(r, on ? OnColour : new Color(0.25f, 0.25f, 0.25f, 0.9f));
                GUI.color = on ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                Widgets.DrawBox(r, on ? 2 : 1);
                GUI.color = Color.white;
                Widgets.DrawHighlightIfMouseover(r);
                TooltipHandler.TipRegion(r, s.name);
                if (Widgets.ButtonInvisible(r) && !on)
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    picked = s.place;
                }
            }
            return picked;
        }

        private static void DrawPickedName(Rect area, float x, string name)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.gray;
            Widgets.Label(new Rect(x, area.center.y - 24f, area.xMax - x, 24f), "Selected:");
            GUI.color = Color.white;
            Widgets.Label(new Rect(x, area.center.y, area.xMax - x, 24f), name);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static string RuleCondition_Name(MarkerRule rule) => MarkerRule.ConditionName(rule.condition).Replace("...", "");

        private static void SetCondition(MarkerRule rule, RuleCondition cond)
        {
            rule.condition = cond;
            switch (cond)
            {
                case RuleCondition.BreakRisk: rule.value = 2f; break;
                case RuleCondition.SkillAtLeast: rule.value = 10f; rule.defName = rule.defName ?? "Shooting"; break;
                case RuleCondition.SkillPassion: rule.value = 1f; rule.defName = rule.defName ?? "Shooting"; break;
                default: if (rule.value > 1f) rule.value = 0.3f; break;
            }
        }

        private static void RuleParams(MarkerRule rule, Rect line)
        {
            if (rule.NeedsValue)
            {
                Widgets.Label(new Rect(line.x, line.y + 3f, 70f, 24f), "Below");
                rule.value = Widgets.HorizontalSlider(new Rect(line.x + 75f, line.y + 6f, 260f, 20f), rule.value, 0.05f, 0.95f, roundTo: 0.05f);
                Widgets.Label(new Rect(line.x + 345f, line.y + 3f, 80f, 24f), Mathf.RoundToInt(rule.value * 100f) + "%");
                return;
            }
            if (rule.condition == RuleCondition.BreakRisk)
            {
                int level = Segmented(new Rect(line.x, line.y, 330f, 26f), new[] { "Minor+", "Major+", "Extreme" }, Mathf.Clamp(Mathf.RoundToInt(rule.value), 1, 3) - 1);
                rule.value = level + 1;
                return;
            }
            if (rule.condition == RuleCondition.HasTrait)
            {
                TraitDef trait = rule.defName != null ? DefDatabase<TraitDef>.GetNamedSilentFail(rule.defName) : null;
                if (Widgets.ButtonText(new Rect(line.x, line.y, 220f, 26f), trait != null ? TraitLabel(trait) : "(choose trait)"))
                {
                    var opts = new List<FloatMenuOption>();
                    var traits = new List<TraitDef>(DefDatabase<TraitDef>.AllDefsListForReading);
                    traits.SortBy(TraitLabel);
                    foreach (TraitDef t in traits)
                    {
                        TraitDef pick = t;
                        opts.Add(new FloatMenuOption(TraitLabel(pick), () => rule.defName = pick.defName));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                return;
            }
            if (rule.NeedsSkill)
            {
                SkillDef skill = rule.defName != null ? DefDatabase<SkillDef>.GetNamedSilentFail(rule.defName) : null;
                if (Widgets.ButtonText(new Rect(line.x, line.y, 140f, 26f), skill?.LabelCap.ToString() ?? "(choose skill)"))
                {
                    var opts = new List<FloatMenuOption>();
                    foreach (SkillDef s in DefDatabase<SkillDef>.AllDefsListForReading)
                    {
                        SkillDef pick = s;
                        opts.Add(new FloatMenuOption(pick.LabelCap, () => rule.defName = pick.defName));
                    }
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
                if (rule.condition == RuleCondition.SkillAtLeast)
                {
                    Widgets.Label(new Rect(line.x + 150f, line.y + 3f, 70f, 24f), "Level");
                    rule.value = Mathf.Round(Widgets.HorizontalSlider(new Rect(line.x + 200f, line.y + 6f, 200f, 20f), rule.value, 0f, 20f));
                    Widgets.Label(new Rect(line.x + 410f, line.y + 3f, 60f, 24f), Mathf.RoundToInt(rule.value) + "+");
                }
                else
                {
                    int p = Segmented(new Rect(line.x + 150f, line.y, 250f, 26f), new[] { "Any passion", "Burning only" }, Mathf.Clamp(Mathf.RoundToInt(rule.value), 1, 2) - 1);
                    rule.value = p + 1;
                }
            }
        }

        private static string TraitLabel(TraitDef t)
        {
            if (t.degreeDatas != null && t.degreeDatas.Count == 1) return t.degreeDatas[0].LabelCap;
            return t.label?.CapitalizeFirst() ?? t.defName;
        }

        private static bool SmallToggle(Rect r, Texture2D icon, bool on, string tooltip)
        {
            Widgets.DrawBoxSolid(r, on ? TileBgOn : TileBg);
            GUI.color = on ? OnColour : new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawBox(r, 1);
            GUI.color = on ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            GUI.DrawTexture(r.ContractedBy(5f), icon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            Widgets.DrawHighlightIfMouseover(r);
            TooltipHandler.TipRegion(r, tooltip + (on ? " (on)" : " (off)"));
            if (Widgets.ButtonInvisible(r))
            {
                (on ? SoundDefOf.Checkbox_TurnedOff : SoundDefOf.Checkbox_TurnedOn).PlayOneShotOnCamera();
                return true;
            }
            return false;
        }

        // ================= Preview =================

        private static List<Pawn> PreviewPawns()
        {
            var list = new List<Pawn>();
            if (Current.ProgramState != ProgramState.Playing || Find.ColonistBar == null) return list;
            foreach (ColonistBar.Entry e in Find.ColonistBar.Entries)
            {
                if (e.pawn != null && !list.Contains(e.pawn)) list.Add(e.pawn);
            }
            return list;
        }

        private static void JumpPreviewToKind(PawnKind kind)
        {
            List<Pawn> pawns = PreviewPawns();
            int i = pawns.FindIndex(p => ReplicaSettings.KindOf(p) == kind);
            if (i >= 0) previewIndex = i;
        }

        private static void DrawPreview(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(10f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 32f), "Preview");
            Text.Font = GameFont.Small;

            List<Pawn> pawns = PreviewPawns();
            // Portrait stage: roomy enough for everything placed outside the tile (bars, markers,
            // weapon, name). Below it, a small "on the map" stage for map markers.
            Rect stage = new Rect(inner.x, inner.y + 74f, inner.width, 262f);
            Widgets.DrawBoxSolid(stage, new Color(0.05f, 0.05f, 0.05f, 0.6f));
            Rect mapStage = new Rect(inner.x, stage.yMax + 22f, inner.width, Mathf.Min(108f, inner.yMax - stage.yMax - 58f));
            Widgets.DrawBoxSolid(mapStage, new Color(0.16f, 0.2f, 0.12f, 0.8f));
            GUI.color = Color.gray;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(stage.x + 4f, stage.y + 2f, 200f, 18f), "Colonist bar");
            Widgets.Label(new Rect(mapStage.x + 4f, mapStage.y - 18f, 200f, 18f), "On the map");
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            if (pawns.Count == 0)
            {
                Rect sel = new Rect(inner.x, inner.y + 38f, inner.width, 30f);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(sel, "Sample pawn");
                Text.Anchor = TextAnchor.UpperLeft;
                Rect tile = PreviewTileRect(stage);
                DrawPreviewFrame(tile);
                DrawMockPortrait(tile);
                DrawMapPreview(mapStage, null);
                GUI.color = Color.gray;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(inner.x, mapStage.yMax + 4f, inner.width, 40f),
                    "Load a save and open these settings from the in-game Options to preview your own pawns.");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                return;
            }

            previewIndex = Mathf.Clamp(previewIndex, 0, pawns.Count - 1);
            Rect selector = new Rect(inner.x, inner.y + 38f, inner.width, 30f);
            if (Widgets.ButtonText(selector.LeftPartPixels(30f), "<"))
            {
                previewIndex = (previewIndex - 1 + pawns.Count) % pawns.Count;
                SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            }
            if (Widgets.ButtonText(selector.RightPartPixels(30f), ">"))
            {
                previewIndex = (previewIndex + 1) % pawns.Count;
                SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            }
            Pawn pawn = pawns[previewIndex];
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(selector.x + 34f, selector.y, selector.width - 68f, selector.height),
                pawn.LabelShortCap + " (" + (previewIndex + 1) + "/" + pawns.Count + ")");
            Text.Anchor = TextAnchor.UpperLeft;

            Rect tileRect = PreviewTileRect(stage);
            DrawPreviewFrame(tileRect);
            DrawRealPortrait(tileRect, pawn);
            DrawMapPreview(mapStage, pawn);

            GUI.color = Color.gray;
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, mapStage.yMax + 4f, inner.width, 40f),
                "Live. " + KindName(ReplicaSettings.KindOf(pawn)) + " framing is used for this pawn.");
            Text.Font = GameFont.Small;
            GUI.color = Color.white;
        }

        // Where the preview portrait tile goes: 2x the normal size, with room around it.
        private static Rect PreviewTileRect(Rect stage)
        {
            float size = ColonistBar.BaseSize.x * 2f;
            return new Rect(stage.center.x - size / 2f, stage.y + 72f, size, size);
        }

        // The group frame (the box behind a group of portraits), as it would look around this tile.
        private static void DrawPreviewFrame(Rect tile)
        {
            if (S.groupFrameOpacity <= 0f) return;
            Color c = S.groupFrameColour;
            c.a = S.groupFrameOpacity;
            Rect frame = tile.ExpandedBy(24f);
            frame.yMax = tile.yMax + 24f;
            Widgets.DrawRectFast(frame, c);
        }

        // Markers around a pawn on the map: the real pawn's markers (or examples if it has none).
        private static void DrawMapPreview(Rect stage, Pawn pawn)
        {
            const float cellPx = 46f;
            Vector2 centre = stage.center;
            Rect body = new Rect(centre.x - cellPx / 2f, centre.y - cellPx / 2f, cellPx, cellPx);
            if (pawn != null)
            {
                GUI.DrawTexture(body.ExpandedBy(6f), PortraitDraw.PortraitFor(pawn, new Vector2(body.width + 12f, body.height + 12f)), ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.color = new Color(0.7f, 0.7f, 0.7f, 0.6f);
                GUI.DrawTexture(body, Icons.Circle);
                GUI.color = Color.white;
            }
            if (!S.markersOnPawns)
            {
                GUI.color = Color.gray;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(stage.x + 4f, stage.yMax - 18f, stage.width, 18f), "Map markers are off");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                return;
            }
            List<Marker> list = pawn != null && MarkerComponent.Instance != null ? MarkerComponent.Instance.MarkersFor(pawn) : null;
            bool example = list == null || !list.Exists(m => m.onPawn);
            if (example)
            {
                list = S.markers.FindAll(m => m.onPawn);
                if (list.Count > 2) list = list.GetRange(0, 2);
            }
            GUI.BeginClip(stage);
            MarkerDraw.DrawAround(centre - stage.position, cellPx, list);
            GUI.EndClip();
            if (example && list.Count > 0)
            {
                GUI.color = Color.gray;
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(stage.x + 4f, stage.yMax - 18f, stage.width, 18f), "Example markers");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }
        }

        // Draws the game's own colonist-bar portrait for this pawn, scaled up.
        private static void DrawRealPortrait(Rect r, Pawn pawn)
        {
            // Temporarily draw the bar at a big scale (and render the portrait bigger) so the
            // preview is sharp, then put the scale back.
            ColonistBar bar = Find.ColonistBar;
            float scale = r.width / ColonistBar.BaseSize.x;
            float oldScale = ColonistBarPatch.CachedScale(bar);
            ColonistBarPatch.CachedScale(bar) = scale;
            PortraitDraw.portraitSizeFactor = scale;
            try
            {
                bar.drawer.DrawColonist(r, pawn, pawn.MapHeld, false, false);
            }
            finally
            {
                ColonistBarPatch.CachedScale(bar) = oldScale;
                PortraitDraw.portraitSizeFactor = 1f;
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
        }

        // No game loaded: a stand-in portrait showing bars and mood colour with sample values.
        private static void DrawMockPortrait(Rect r)
        {
            float size = r.width;
            GUI.color = new Color(1f, 1f, 1f, S.backgroundOpacity);
            GUI.DrawTexture(r, ColonistBar.BGTex);
            GUI.color = Color.white;

            float[] moodSample = { 0.1f, 0.25f, 0.35f, 0.55f, 0.9f };
            float mood = moodSample[sampleMood];
            Rect fill = r.ContractedBy(4f);
            fill.yMin = fill.yMax - fill.height * mood;
            Color mc = S.colourMood ? S.moodColor[sampleMood] : new Color(0.4f, 0.47f, 0.53f);
            mc.a = S.colourMood ? S.moodFillOpacity : 0.44f;
            Widgets.DrawBoxSolid(fill, mc);

            Widgets.DrawTextureFitted(r.ContractedBy(size * 0.2f), Icons.Tex("UI/Icons/ColonistBar/Idle"), 1f, 0.35f);

            float[] sample = { mood, 0.6f, 0.35f, 0.8f, 0.5f, 0.95f };
            DrawNeedBarsSample(r, sample);

            if (S.showWorkTarget)
            {
                Rect icon = PortraitDraw.CornerRect(r, S.workTargetCorner, S.workTargetSize);
                Widgets.DrawBoxSolid(icon, new Color(0f, 0f, 0f, 0.45f));
                GUI.DrawTexture(icon.ContractedBy(2f), Icons.Box);
            }
            if (S.markersOnPortraits && S.markers.Count > 0)
            {
                MarkerDraw.DrawPortraitRow(r, S.markers.GetRange(0, Mathf.Min(2, S.markers.Count)), 1f);
            }
            if (S.showLabel)
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperCenter;
                Rect label = new Rect(r.center.x - 40f, r.yMax - 4f, 80f, 16f);
                Widgets.DrawBoxSolid(label, new Color(0f, 0f, 0f, 0.5f));
                Widgets.Label(label, "Sample pawn");
                Text.Anchor = TextAnchor.UpperLeft;
                Text.Font = GameFont.Small;
            }
            if (PortraitDraw.ShouldShowWeapon(true))
            {
                Texture2D gun = Icons.Thing("Gun_AssaultRifle", "UI/Commands/Attack");
                PortraitDraw.DrawWeaponIcon(r, ir =>
                {
                    GUI.color = new Color(1f, 1f, 1f, S.weaponOpacity);
                    GUI.DrawTexture(ir, gun, ScaleMode.ScaleToFit);
                    GUI.color = Color.white;
                }, 1f);
            }
        }

        private static void DrawNeedBarsSample(Rect r, float[] sample)
        {
            PortraitDraw.DrawNeedBars(r, i => i == (int)NeedBar.Energy ? -1f : sample[i], null, 1f);
        }

        // ================= Widgets =================

        // A square button with an icon and caption; highlighted when "on".
        private static bool Tile(Rect r, Texture2D icon, string caption, bool on, string tooltip)
        {
            Widgets.DrawBoxSolid(r, on ? TileBgOn : TileBg);
            GUI.color = on ? OnColour : new Color(1f, 1f, 1f, 0.25f);
            Widgets.DrawBox(r, on ? 2 : 1);
            GUI.color = Color.white;
            Widgets.DrawHighlightIfMouseover(r);

            float iconSize = Mathf.Min(32f, r.height - 26f);
            Rect iconRect = new Rect(r.center.x - iconSize / 2f, r.y + 6f, iconSize, iconSize);
            GUI.color = on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(iconRect, icon);
            GUI.color = on ? Color.white : Color.gray;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.LowerCenter;
            Widgets.Label(new Rect(r.x + 2f, r.y, r.width - 4f, r.height - 3f), caption);
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            GUI.color = Color.white;

            if (tooltip != null) TooltipHandler.TipRegion(r, tooltip);
            if (Widgets.ButtonInvisible(r))
            {
                (on ? SoundDefOf.Checkbox_TurnedOff : SoundDefOf.Checkbox_TurnedOn).PlayOneShotOnCamera();
                return true;
            }
            return false;
        }

        private static void ToggleRow(Cursor y, params (Texture2D icon, string label, Func<bool> get, Action<bool> set, string tip)[] items)
        {
            Rect row = y.Row(68f);
            float w = Mathf.Min(140f, (row.width - (items.Length - 1) * 6f) / items.Length);
            for (int i = 0; i < items.Length; i++)
            {
                Rect r = new Rect(row.x + i * (w + 6f), row.y, w, row.height);
                bool on = items[i].get();
                if (Tile(r, items[i].icon, items[i].label, on, items[i].tip))
                {
                    items[i].set(!on);
                }
            }
            y.Gap(4f);
        }

        // A row of joined buttons; returns the selected index.
        private static int Segmented(Rect r, string[] labels, int selected)
        {
            float w = r.width / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                Rect b = new Rect(r.x + i * w, r.y, w - 2f, r.height);
                bool on = i == selected;
                Widgets.DrawBoxSolid(b, on ? TileBgOn : TileBg);
                GUI.color = on ? OnColour : new Color(1f, 1f, 1f, 0.25f);
                Widgets.DrawBox(b, on ? 2 : 1);
                GUI.color = on ? Color.white : Color.gray;
                Widgets.DrawHighlightIfMouseover(b);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(b, labels[i]);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                if (Widgets.ButtonInvisible(b) && !on)
                {
                    SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    selected = i;
                }
            }
            return selected;
        }

        private static float Slider(Cursor y, string label, float value, float min, float max, string valueText)
        {
            Rect r = y.Row(28f);
            Widgets.Label(r.LeftPartPixels(150f), label);
            Rect valueRect = r.RightPartPixels(110f);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(valueRect, valueText);
            Text.Anchor = TextAnchor.UpperLeft;
            Rect slider = new Rect(r.x + 155f, r.y + 6f, r.width - 155f - 115f, 20f);
            return Widgets.HorizontalSlider(slider, value, min, max);
        }

        private static void Swatch(Rect r, Color colour, string title, Action<Color> set)
        {
            Widgets.DrawBoxSolid(r, colour);
            GUI.color = new Color(1f, 1f, 1f, 0.5f);
            Widgets.DrawBox(r);
            GUI.color = Color.white;
            Widgets.DrawHighlightIfMouseover(r);
            TooltipHandler.TipRegion(r, "Click to change colour");
            if (Widgets.ButtonInvisible(r))
            {
                Find.WindowStack.Add(new Dialog_ChooseColor(title, colour, Palette, set));
            }
        }

        private static List<Color> palette;

        private static List<Color> Palette
        {
            get
            {
                if (palette == null)
                {
                    palette = new List<Color>();
                    float[] vals = { 1f, 0.8f, 0.6f };
                    float[] sats = { 0.35f, 0.65f, 0.9f };
                    foreach (float v in vals)
                    {
                        foreach (float s in sats)
                        {
                            for (int h = 0; h < 18; h++)
                            {
                                palette.Add(Color.HSVToRGB(h / 18f, s, v));
                            }
                        }
                    }
                    for (int g = 0; g <= 8; g++)
                    {
                        float v = g / 8f;
                        palette.Add(new Color(v, v, v));
                    }
                }
                return palette;
            }
        }

        private static string KindName(PawnKind kind)
        {
            switch (kind)
            {
                case PawnKind.Animal: return "Animal";
                case PawnKind.Mech: return "Mech";
                default: return "Colonist";
            }
        }

        // Simple top-to-bottom layout helper.
        private class Cursor
        {
            private readonly Rect area;
            public float Y;

            public Cursor(Rect area)
            {
                this.area = area;
                Y = area.y;
            }

            public Rect Row(float height)
            {
                Rect r = new Rect(area.x, Y, area.width, height);
                Y += height + 4f;
                return r;
            }

            public void Gap(float h = 10f) => Y += h;

            public void Header(string text)
            {
                if (Y > area.y) Gap(8f);
                Text.Font = GameFont.Medium;
                Widgets.Label(Row(32f), text);
                Text.Font = GameFont.Small;
            }

            public void Label(string text) => Widgets.Label(Row(24f), text);

            public void Note(string text)
            {
                GUI.color = Color.gray;
                float h = Text.CalcHeight(text, area.width);
                Widgets.Label(Row(h), text);
                GUI.color = Color.white;
            }
        }
    }
}
