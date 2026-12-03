using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorldReplica
{
    // Everything drawn on a colonist-bar portrait, driven by the settings.
    public static class PortraitDraw
    {
        private static Pawn current;

        private static readonly Action<ColonistBarColonistDrawer, Rect, Pawn> OriginalDrawIcons =
            AccessTools.MethodDelegate<Action<ColonistBarColonistDrawer, Rect, Pawn>>(
                AccessTools.Method(typeof(ColonistBarColonistDrawer), "DrawIcons"));

        private static ReplicaSettings S => RimWorldReplicaMod.Settings;

        public static void Begin(Pawn pawn, Rect rect)
        {
            current = pawn;
            entryAlpha = 1f;
        }
        public static void End() => current = null;

        // ---------- Game's own steps, routed through here ----------

        // Entry transparency (dimmed when the pawn is on another map), captured for the overlays.
        private static float entryAlpha = 1f;

        public static void DrawBackground(Rect rect, Texture tex)
        {
            entryAlpha = GUI.color.a;
            if (S.backgroundOpacity <= 0f) return;
            Color old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * S.backgroundOpacity);
            GUI.DrawTexture(rect, tex);
            GUI.color = old;
        }

        public static void DrawMoodAtlas(Rect rect, Texture2D atlas)
        {
            if (S.showMoodGlow) Widgets.DrawAtlas(rect, atlas);
        }

        public static void DrawMoodGradient(Rect rect, Texture tex)
        {
            if (S.showMoodGlow) GUI.DrawTexture(rect, tex);
        }

        public static void DrawMoodTint(Rect rect, Color color)
        {
            if (S.showMoodGlow) Widgets.DrawBoxSolid(rect, color);
        }

        // The mood level fill behind the portrait: grey in the base game, colour-coded here.
        public static void DrawMoodFill(Rect rect, Texture tex)
        {
            if (!S.colourMood || current == null)
            {
                GUI.DrawTexture(rect, tex);
                return;
            }
            Color c = MoodColour(current);
            c.a = S.moodFillOpacity * GUI.color.a;
            Widgets.DrawBoxSolid(rect, c);
        }

        public static void DrawIcons(ColonistBarColonistDrawer drawer, Rect rect, Pawn pawn)
        {
            if (S.showStatusIcons) OriginalDrawIcons(drawer, rect, pawn);
        }

        public static void DrawLabel(Pawn pawn, Vector2 pos, float alpha, float truncateToWidth,
            Dictionary<string, string> cache, GameFont font, bool alwaysDrawBg, bool alignCenter)
        {
            if (S.showLabel) GenMapUI.DrawPawnLabel(pawn, pos, alpha, truncateToWidth, cache, font, alwaysDrawBg, alignCenter);
        }

        // Same parameters as PortraitsCache.Get, so it can replace that call directly.
        public static RenderTexture GetPortrait(Pawn pawn, Vector2 size, Rot4 rotation, Vector3 cameraOffset, float cameraZoom,
            bool supersample, bool compensateForUIScale, bool renderHeadgear, bool renderClothes,
            IReadOnlyDictionary<Apparel, Color> overrideApparelColors, Color? overrideHairColor, bool stylingStation,
            PawnHealthState? healthStateOverride)
        {
            return PortraitFor(pawn, size * portraitSizeFactor);
        }

        // Bigger than 1 only while the settings preview is drawing, for a sharp large portrait.
        public static float portraitSizeFactor = 1f;

        public static RenderTexture PortraitFor(Pawn pawn, Vector2 size)
        {
            Framing f = S.FramingFor(ReplicaSettings.KindOf(pawn));
            return PortraitsCache.Get(pawn, size, new Rot4(f.facing), new Vector3(f.offsetX, 0f, f.offsetZ), f.zoom,
                renderHeadgear: f.headgear, renderClothes: f.clothes);
        }

        public static void DrawPortrait(Rect rect, Texture tex)
        {
            Color old = GUI.color;
            float light = current != null ? Brightness(current) : 1f;
            GUI.color = new Color(old.r * light, old.g * light, old.b * light, old.a);

            Pawn other = current != null && S.splitWithTargetPawn ? TargetPawn(current) : null;
            if (other == null)
            {
                GUI.DrawTexture(rect, tex);
            }
            else
            {
                // Left half: this pawn. Right half: the pawn it's working on.
                var half = new Rect(0.25f, 0f, 0.5f, 1f);
                GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, rect.width / 2f, rect.height), tex, half);
                float otherLight = Brightness(other);
                GUI.color = new Color(old.r * otherLight, old.g * otherLight, old.b * otherLight, old.a);
                GUI.DrawTextureWithTexCoords(new Rect(rect.center.x, rect.y, rect.width / 2f, rect.height),
                    PortraitFor(other, ColonistBarColonistDrawer.PawnTextureSize * portraitSizeFactor), half);
                GUI.color = new Color(1f, 1f, 1f, old.a * 0.5f);
                Widgets.DrawLineVertical(rect.center.x, rect.y, rect.height);
            }
            GUI.color = old;
        }

        // ---------- Extras drawn on top ----------

        public static void DrawOverlays(Rect rect, Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return;
            float alpha = entryAlpha;
            DrawNeedBars(rect, i => NeedValue(pawn, i), pawn, alpha);
            if (S.showWorkTarget)
            {
                Thing target = WorkTarget(pawn);
                if (target != null)
                {
                    Rect iconRect = CornerRect(rect, S.workTargetCorner, S.workTargetSize);
                    Widgets.DrawBoxSolid(iconRect, new Color(0f, 0f, 0f, 0.45f * alpha));
                    Widgets.ThingIcon(iconRect.ContractedBy(1f), target, alpha);
                }
            }
            DrawWeapon(rect, pawn, alpha);
            MarkerDraw.DrawOnPortrait(rect, pawn, alpha);
        }

        // The weapon icon. The game normally draws it under the portrait; we hide that and draw it here
        // instead, so it can be moved and styled (and shows up in the settings preview).
        public static void DrawWeapon(Rect rect, Pawn pawn, float alpha)
        {
            ThingWithComps weapon = pawn.equipment?.Primary;
            if (weapon == null || !weapon.def.IsWeapon) return;
            if (pawn.RaceProps.IsMechanoid && !S.weaponForMechs) return;
            if (!ShouldShowWeapon(pawn.Drafted)) return;
            DrawWeaponIcon(rect, r => Widgets.ThingIcon(r, weapon, alpha * S.weaponOpacity, null, stackOfOne: true), alpha);
        }

        public static bool ShouldShowWeapon(bool drafted)
        {
            switch (S.weaponShow)
            {
                case WeaponShow.Never: return false;
                case WeaponShow.Always: return true;
                case WeaponShow.WhenDrafted: return drafted;
                default:
                    return Prefs.ShowWeaponsUnderPortraitMode == ShowWeaponsUnderPortraitMode.Always
                        || (Prefs.ShowWeaponsUnderPortraitMode == ShowWeaponsUnderPortraitMode.WhileDrafted && drafted);
            }
        }

        public static void DrawWeaponIcon(Rect rect, Action<Rect> drawIcon, float alpha)
        {
            float size = rect.width * S.weaponSize;
            float x, y;
            switch (S.weaponPlace)
            {
                case WeaponPlace.Above: x = rect.center.x - size / 2f; y = rect.y - size - 2f; break;
                case WeaponPlace.OutsideLeft: x = rect.x - size - 2f; y = rect.center.y - size / 2f; break;
                case WeaponPlace.OutsideRight: x = rect.xMax + 2f; y = rect.center.y - size / 2f; break;
                case WeaponPlace.TopLeft: x = rect.x + 1f; y = rect.y + 1f; break;
                case WeaponPlace.TopRight: x = rect.xMax - size - 1f; y = rect.y + 1f; break;
                case WeaponPlace.BottomLeft: x = rect.x + 1f; y = rect.yMax - size - 1f; break;
                case WeaponPlace.BottomRight: x = rect.xMax - size - 1f; y = rect.yMax - size - 1f; break;
                case WeaponPlace.Centre: x = rect.center.x - size / 2f; y = rect.center.y - size / 2f; break;
                default:
                    // Same spot as the game: centred, just under the portrait.
                    x = rect.center.x - size / 2f;
                    y = rect.yMax + rect.height * 0.05f + (rect.height - size) / 2f;
                    break;
            }
            Rect r = new Rect(x + S.weaponOffsetX * rect.width, y + S.weaponOffsetY * rect.height, size, size);
            if (S.weaponBackground != IconBackground.None)
            {
                Color bg = S.weaponBackgroundColour;
                bg.a *= alpha * S.weaponOpacity;
                if (S.weaponBackground == IconBackground.Circle)
                {
                    Color old = GUI.color;
                    GUI.color = bg;
                    GUI.DrawTexture(r, Icons.Circle);
                    GUI.color = old;
                }
                else
                {
                    Widgets.DrawBoxSolid(r, bg);
                }
            }
            drawIcon(S.weaponBackground != IconBackground.None ? r.ContractedBy(size * 0.12f) : r);
        }

        // Replaces the game's own weapon drawing under the portrait (we draw it ourselves).
        public static void SkipGameWeapon(Rect rect, Thing thing, float alpha, Rot4? rot, bool stackOfOne, float scale, bool grayscale)
        {
        }

        // values(i) returns 0..1, or a negative number when the pawn doesn't have that need.
        public static void DrawNeedBars(Rect rect, Func<int, float> values, Pawn pawnForMood, float alpha)
        {
            var shown = new List<int>();
            var levels = new List<float>();
            for (int i = 0; i < S.barOn.Length; i++)
            {
                if (!S.barOn[i]) continue;
                float v = values(i);
                if (v < 0f) continue;
                shown.Add(i);
                levels.Add(Mathf.Clamp01(v));
            }
            if (shown.Count == 0) return;

            float scale = rect.width / ColonistBar.BaseSize.x;
            float t = Mathf.Max(1f, S.barThickness * scale);
            float gap = Mathf.Max(1f, scale);
            bool horizontal = S.barSide == BarSide.Bottom || S.barSide == BarSide.Top;
            Rect inner = rect.ContractedBy(2f * scale);
            for (int n = 0; n < shown.Count; n++)
            {
                int i = shown[n];
                // Distance of this bar from the edge it hugs.
                float step = n * (t + gap);
                Rect bar;
                if (!S.barsOutside)
                {
                    switch (S.barSide)
                    {
                        case BarSide.Right: bar = new Rect(inner.xMax - t - step, inner.y, t, inner.height); break;
                        case BarSide.Bottom: bar = new Rect(inner.x, inner.yMax - t - step, inner.width, t); break;
                        case BarSide.Top: bar = new Rect(inner.x, inner.y + step, inner.width, t); break;
                        default: bar = new Rect(inner.x + step, inner.y, t, inner.height); break;
                    }
                }
                else
                {
                    // Outside the tile. Below, leave room for the name label when it's shown.
                    float below = rect.yMax + (S.showLabel ? 16f : 2f * scale);
                    switch (S.barSide)
                    {
                        case BarSide.Right: bar = new Rect(rect.xMax + gap + step, rect.y, t, rect.height); break;
                        case BarSide.Bottom: bar = new Rect(rect.x, below + step, rect.width, t); break;
                        case BarSide.Top: bar = new Rect(rect.x, rect.y - gap - t - step, rect.width, t); break;
                        default: bar = new Rect(rect.x - gap - t - step, rect.y, t, rect.height); break;
                    }
                }
                Color colour = BarColour(i, pawnForMood, levels[n]);
                Widgets.DrawBoxSolid(bar, new Color(0f, 0f, 0f, 0.55f * S.barOpacity * alpha));
                Rect fill = bar;
                if (horizontal)
                {
                    fill.width = bar.width * levels[n];
                }
                else
                {
                    fill.yMin = bar.yMax - bar.height * levels[n];
                }
                colour.a = S.barOpacity * alpha;
                Widgets.DrawBoxSolid(fill, colour);
            }
        }

        public static Color BarColour(int bar, Pawn pawn, float level)
        {
            if (bar == (int)NeedBar.Mood && S.moodBarUsesMoodColours)
            {
                return pawn != null ? MoodColour(pawn) : S.moodColor[(int)LevelFromValue(level, MoodThreshold.None)];
            }
            return S.barColor[bar];
        }

        public static float NeedValue(Pawn pawn, int bar)
        {
            Pawn_NeedsTracker needs = pawn.needs;
            switch ((NeedBar)bar)
            {
                case NeedBar.Mood: return needs?.mood?.CurLevelPercentage ?? -1f;
                case NeedBar.Food: return needs?.food?.CurLevelPercentage ?? -1f;
                case NeedBar.Rest: return needs?.rest?.CurLevelPercentage ?? -1f;
                case NeedBar.Energy: return needs?.energy?.CurLevelPercentage ?? -1f;
                case NeedBar.Recreation: return needs?.joy?.CurLevelPercentage ?? -1f;
                case NeedBar.Health: return pawn.health?.summaryHealth?.SummaryHealthPercent ?? -1f;
            }
            return -1f;
        }

        public static Color MoodColour(Pawn pawn)
        {
            float level = pawn.needs?.mood?.CurLevelPercentage ?? 0.5f;
            return S.moodColor[(int)LevelFromValue(level, MoodThresholdExtensions.CurrentMoodThresholdFor(pawn))];
        }

        public static MoodLevel LevelFromValue(float level, MoodThreshold threshold)
        {
            switch (threshold)
            {
                case MoodThreshold.Extreme: return MoodLevel.Extreme;
                case MoodThreshold.Major: return MoodLevel.Major;
                case MoodThreshold.Minor: return MoodLevel.Minor;
            }
            return level >= S.happyAbove ? MoodLevel.Happy : MoodLevel.Content;
        }

        // 1 in good light, lower in the dark.
        public static float Brightness(Pawn pawn)
        {
            if (!S.darkenInDarkness || !pawn.Spawned || pawn.Map == null) return 1f;
            float glow = pawn.Map.glowGrid.GroundGlowAt(pawn.Position);
            float dark = 1f - Mathf.Clamp01(glow / 0.5f);
            return 1f - dark * S.darknessStrength;
        }

        // What the pawn is carrying, or the thing its current job is about.
        public static Thing WorkTarget(Pawn pawn)
        {
            Thing carried = pawn.carryTracker?.CarriedThing;
            if (carried != null) return carried;
            Job job = pawn.CurJob;
            if (job == null) return null;
            Thing t = job.targetA.Thing;
            if (t == null || t == pawn || t is Pawn) return null;
            return t;
        }

        public static Pawn TargetPawn(Pawn pawn)
        {
            Job job = pawn.CurJob;
            if (job == null) return null;
            if (job.targetA.Thing is Pawn a && a != pawn) return a;
            if (job.targetB.Thing is Pawn b && b != pawn) return b;
            return null;
        }

        public static Rect CornerRect(Rect rect, Corner corner, float sizeFraction)
        {
            float size = rect.width * sizeFraction;
            float x = corner == Corner.TopLeft || corner == Corner.BottomLeft ? rect.x + 1f : rect.xMax - size - 1f;
            float y = corner == Corner.TopLeft || corner == Corner.TopRight ? rect.y + 1f : rect.yMax - size - 1f;
            return new Rect(x, y, size, size);
        }
    }
}
