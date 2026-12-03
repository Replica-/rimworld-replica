using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    public static class MarkerDraw
    {
        private static ReplicaSettings S => RimWorldReplicaMod.Settings;

        public static void DrawMarker(Rect r, Marker m, float alpha, bool tooltip)
        {
            Color old = GUI.color;
            if (m.background)
            {
                Color bg = m.backgroundColour;
                GUI.color = new Color(bg.r, bg.g, bg.b, bg.a * alpha);
                GUI.DrawTexture(r, Icons.Circle);
            }
            Rect iconRect = m.background ? r.ContractedBy(r.width * 0.18f) : r;
            Texture2D tex = m.Texture;
            // A thin dark outline keeps the icon readable on any background.
            float o = Mathf.Max(1f, r.width / 40f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f * alpha);
            GUI.DrawTexture(new Rect(iconRect.x - o, iconRect.y, iconRect.width, iconRect.height), tex, ScaleMode.ScaleToFit);
            GUI.DrawTexture(new Rect(iconRect.x + o, iconRect.y, iconRect.width, iconRect.height), tex, ScaleMode.ScaleToFit);
            GUI.DrawTexture(new Rect(iconRect.x, iconRect.y - o, iconRect.width, iconRect.height), tex, ScaleMode.ScaleToFit);
            GUI.DrawTexture(new Rect(iconRect.x, iconRect.y + o, iconRect.width, iconRect.height), tex, ScaleMode.ScaleToFit);
            GUI.color = new Color(m.tint.r, m.tint.g, m.tint.b, m.tint.a * alpha);
            GUI.DrawTexture(iconRect, tex, ScaleMode.ScaleToFit);
            GUI.color = old;
            if (tooltip) TooltipHandler.TipRegion(r, m.name);
        }

        // On the colonist-bar portrait.
        public static void DrawOnPortrait(Rect rect, Pawn pawn, float alpha)
        {
            if (!S.markersOnPortraits) return;
            MarkerComponent comp = MarkerComponent.Instance;
            if (comp == null) return;
            List<Marker> list = comp.MarkersFor(pawn);
            DrawPortraitRow(rect, list, alpha);
        }

        public static void DrawPortraitRow(Rect rect, List<Marker> list, float alpha)
        {
            int count = 0;
            foreach (Marker m in list)
            {
                if (m.onPortrait) count++;
            }
            count = Mathf.Min(count, S.portraitMarkerMax);
            if (count == 0) return;

            float size = rect.width * S.portraitMarkerSize;
            const float gap = 1f;
            bool vertical = S.portraitMarkerVertical;
            float w = vertical ? size : count * size + (count - 1) * gap;
            float h = vertical ? count * size + (count - 1) * gap : size;
            float below = rect.yMax + (S.showLabel ? 16f : 2f);

            // Top-left corner of the whole group of markers.
            float x, y;
            switch (S.portraitMarkerPlace)
            {
                case MarkerPlace.TopRight: x = rect.xMax - 1f - w; y = rect.y + 1f; break;
                case MarkerPlace.BottomLeft: x = rect.x + 1f; y = rect.yMax - 1f - h; break;
                case MarkerPlace.BottomRight: x = rect.xMax - 1f - w; y = rect.yMax - 1f - h; break;
                case MarkerPlace.TopCentre: x = rect.center.x - w / 2f; y = rect.y + 1f; break;
                case MarkerPlace.BottomCentre: x = rect.center.x - w / 2f; y = rect.yMax - 1f - h; break;
                case MarkerPlace.Centre: x = rect.center.x - w / 2f; y = rect.center.y - h / 2f; break;
                case MarkerPlace.LeftMiddle: x = rect.x + 1f; y = rect.center.y - h / 2f; break;
                case MarkerPlace.RightMiddle: x = rect.xMax - 1f - w; y = rect.center.y - h / 2f; break;
                case MarkerPlace.AboveTile: x = rect.center.x - w / 2f; y = rect.y - 2f - h; break;
                case MarkerPlace.BelowTile: x = rect.center.x - w / 2f; y = below; break;
                case MarkerPlace.OutsideLeft: x = rect.x - 2f - w; y = rect.y; break;
                case MarkerPlace.OutsideRight: x = rect.xMax + 2f; y = rect.y; break;
                default: x = rect.x + 1f; y = rect.y + 1f; break;
            }
            x += S.portraitMarkerOffsetX * rect.width;
            y += S.portraitMarkerOffsetY * rect.height;

            int shown = 0;
            foreach (Marker m in list)
            {
                if (!m.onPortrait) continue;
                if (shown >= count) break;
                float step = shown * (size + gap);
                DrawMarker(vertical ? new Rect(x, y + step, size, size) : new Rect(x + step, y, size, size), m, alpha, true);
                shown++;
            }
        }

        // Over the pawn on the map.
        public static void DrawOverPawn(Pawn pawn) => DrawOverPawn(pawn, pawn.DrawPos);

        // Pawns inside buildings (biosculpter pods, cryptosleep caskets...) aren't drawn on the map,
        // so their markers go over the building instead. The list is refreshed a few times a second.
        private static readonly List<Pawn> heldPawns = new List<Pawn>();
        private static int heldPawnsFrame = -999;
        private static Map heldPawnsMap;

        public static void DrawHeldPawns(Map map)
        {
            if (!S.markersOnPawns || map == null) return;
            if (map != heldPawnsMap || Time.frameCount - heldPawnsFrame > 20)
            {
                heldPawnsMap = map;
                heldPawnsFrame = Time.frameCount;
                heldPawns.Clear();
                foreach (Pawn p in map.mapPawns.AllPawnsUnspawned)
                {
                    if ((p.Faction == Faction.OfPlayer || p.IsPrisonerOfColony) && p.SpawnedParentOrMe is Building)
                    {
                        heldPawns.Add(p);
                    }
                }
            }
            CellRect view = Find.CameraDriver.CurrentViewRect;
            foreach (Pawn p in heldPawns)
            {
                Thing holder = p.SpawnedParentOrMe;
                if (holder == null || !holder.Spawned || holder.Map != map || !view.Contains(holder.Position)) continue;
                DrawOverPawn(p, holder.DrawPos);
            }
        }

        public static void DrawOverPawn(Pawn pawn, Vector3 at)
        {
            if (!S.markersOnPawns) return;
            MarkerComponent comp = MarkerComponent.Instance;
            if (comp == null) return;
            DrawAround(at.MapToUIPosition(), Find.CameraDriver.CellSizePixels, comp.MarkersFor(pawn));
        }

        // Lays out the map markers around a pawn at this screen position (also used by the preview).
        public static void DrawAround(Vector2 pawnPos, float cellPx, List<Marker> list)
        {
            int count = 0;
            foreach (Marker m in list)
            {
                if (m.onPawn) count++;
            }
            if (count == 0) return;

            float px = S.pawnMarkerSize * cellPx;
            if (px < 6f) return; // too zoomed out to be useful

            // Direction from the pawn (screen space: +y is down), scaled by the distance setting.
            float dx = 0f, dy = 0f;
            switch (S.pawnMarkerPlace)
            {
                case PawnMarkerPlace.Above: dy = -1f; break;
                case PawnMarkerPlace.Below: dy = 1f; break;
                case PawnMarkerPlace.Left: dx = -1f; break;
                case PawnMarkerPlace.Right: dx = 1f; break;
                case PawnMarkerPlace.AboveLeft: dx = -0.75f; dy = -0.75f; break;
                case PawnMarkerPlace.AboveRight: dx = 0.75f; dy = -0.75f; break;
                case PawnMarkerPlace.BelowLeft: dx = -0.75f; dy = 0.75f; break;
                case PawnMarkerPlace.BelowRight: dx = 0.75f; dy = 0.75f; break;
            }
            Vector2 point = pawnPos + new Vector2(dx, dy) * S.pawnMarkerHeight * cellPx;

            const float gap = 2f;
            bool vertical = S.pawnMarkerVertical;
            float w = vertical ? px : count * px + (count - 1) * gap;
            float h = vertical ? count * px + (count - 1) * gap : px;
            // Grow away from the pawn: to the left when on the left, upwards when above, and so on.
            float x = dx < 0f ? point.x - w + px / 2f : dx > 0f ? point.x - px / 2f : point.x - w / 2f;
            float y = dy < 0f ? point.y - h + px / 2f : dy > 0f ? point.y - px / 2f : point.y - h / 2f;

            int n = 0;
            foreach (Marker m in list)
            {
                if (!m.onPawn) continue;
                float step = n * (px + gap);
                DrawMarker(vertical ? new Rect(x, y + step, px, px) : new Rect(x + step, y, px, px), m, 1f, false);
                n++;
            }
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.DrawGUIOverlay))]
    public static class PawnOverlayPatch
    {
        public static void Postfix(Pawn __instance)
        {
            if (!__instance.Spawned) return;
            if (__instance.Faction != Faction.OfPlayer && !__instance.IsPrisonerOfColony) return;
            MarkerDraw.DrawOverPawn(__instance);
        }
    }

    [HarmonyPatch(typeof(ThingOverlays), nameof(ThingOverlays.ThingOverlaysOnGUI))]
    public static class HeldPawnOverlayPatch
    {
        public static void Postfix()
        {
            if (Event.current.type != EventType.Repaint) return;
            MarkerDraw.DrawHeldPawns(Find.CurrentMap);
        }
    }

    // A "Markers" button on selected colonists, animals, mechs and prisoners.
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class PawnGizmoPatch
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;
            if (__instance.Faction == Faction.OfPlayer || __instance.IsPrisonerOfColony)
            {
                yield return new Command_Markers(__instance);
            }
        }
    }

    public class Command_Markers : Command
    {
        private readonly Pawn pawn;

        public Command_Markers(Pawn pawn)
        {
            this.pawn = pawn;
            defaultLabel = "Markers";
            defaultDesc = "Add or remove markers on this pawn. Markers can also be added automatically by rules (Mod Settings > RimWorld Replica Portraits & Markers > Markers).";
            icon = Icons.Tex("UI/Icons/ColonistBar/Inspired");
            Order = 2000f;
        }

        public override bool GroupsWith(Gizmo other) => other is Command_Markers;

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            OpenMenu(new List<Pawn> { pawn });
        }

        public override void ProcessGroupInput(Event ev, List<Gizmo> group)
        {
            var pawns = new List<Pawn>();
            foreach (Gizmo g in group)
            {
                if (g is Command_Markers c) pawns.Add(c.pawn);
            }
            base.ProcessInput(ev);
            OpenMenu(pawns);
        }

        private static void OpenMenu(List<Pawn> pawns)
        {
            MarkerComponent comp = MarkerComponent.Instance;
            ReplicaSettings s = RimWorldReplicaMod.Settings;
            if (comp == null) return;
            var options = new List<FloatMenuOption>();
            foreach (Marker m in s.markers)
            {
                Marker marker = m;
                bool all = pawns.TrueForAll(p => comp.Has(p, marker.id));
                bool some = pawns.Exists(p => comp.Has(p, marker.id));
                string tick = all ? "[x] " : some ? "[-] " : "[  ] ";
                options.Add(new FloatMenuOption(tick + marker.name, () =>
                {
                    foreach (Pawn p in pawns) comp.Set(p, marker.id, !all);
                }, marker.Texture, marker.tint));
            }
            options.Add(new FloatMenuOption("Remove all hand-placed markers", () =>
            {
                foreach (Pawn p in pawns) comp.Clear(p);
            }));
            options.Add(new FloatMenuOption("Edit markers and rules...", SettingsUI.OpenMarkers));
            Find.WindowStack.Add(new FloatMenu(options, pawns.Count == 1 ? pawns[0].LabelShortCap : pawns.Count + " pawns"));
        }
    }
}
