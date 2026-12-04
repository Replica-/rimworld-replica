using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // A body picture beside the Health tab: head, torso, arms and legs coloured by how hurt they are,
    // flashing where they bleed, with each zone's injuries on hover. Can be minimised.
    public static class BodyHealthPanel
    {
        public static Rect? LastRect;

        private enum Zone { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }

        private static readonly string[] ZoneNames = { "Head", "Torso", "Left arm", "Right arm", "Left leg", "Right leg" };

        // Zone shapes in a 120 x 190 picture.
        private static readonly Rect[] ZoneRects =
        {
            new Rect(42f, 0f, 36f, 38f),
            new Rect(34f, 42f, 52f, 70f),
            new Rect(12f, 42f, 19f, 74f),
            new Rect(89f, 42f, 19f, 74f),
            new Rect(36f, 115f, 22f, 75f),
            new Rect(62f, 115f, 22f, 75f),
        };

        private const float Width = 200f;
        private const float FullHeight = 300f;
        private const float HeaderHeight = 24f;

        private static readonly AccessTools.FieldRef<InspectTabBase, Vector2> TabSize =
            AccessTools.FieldRefAccess<InspectTabBase, Vector2>("size");

        private static Pawn SelectedPawn()
        {
            Thing t = Find.Selector.NumSelected == 1 ? Find.Selector.SingleSelectedThing : null;
            if (t is Corpse c) return c.InnerPawn;
            return t as Pawn;
        }

        public static void OnGUI()
        {
            LastRect = null;
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            if (!s.bodyHealth || Find.MainTabsRoot.OpenTab != MainButtonDefOf.Inspect) return;
            var inspect = Find.WindowStack.WindowOfType<MainTabWindow_Inspect>();
            if (inspect == null || inspect.OpenTabType != typeof(ITab_Pawn_Health)) return;
            Pawn pawn = SelectedPawn();
            if (pawn == null || pawn.health?.hediffSet == null) return;
            InspectTabBase tab = inspect.CurTabs?.FirstOrDefault(x => x.GetType() == typeof(ITab_Pawn_Health));
            if (tab == null) return;

            Vector2 size = TabSize(tab);
            float tabTop = inspect.PaneTopY - 30f - size.y;
            float height = s.bodyHealthMinimised ? HeaderHeight + 8f : FullHeight;
            Rect home = new Rect(size.x + 2f, tabTop, Width, height);
            LastRect = home;
            ElementLayout layout = s.Layout(Hud.BodyHealth);
            if (layout.hidden) return;
            Rect r = new Rect(home.position + layout.offset, home.size);

            Find.WindowStack.ImmediateWindow(0x52424850, r, WindowLayer.GameUI, () =>
            {
                Theme.DrawHudPanel(r.AtZero());
                Draw(r.AtZero().ContractedBy(4f), pawn, s);
            }, doBackground: false, absorbInputAroundWindow: false, shadowAlpha: 0f);
        }

        private static void Draw(Rect inner, Pawn pawn, UiSettings s)
        {
            Text.Font = GameFont.Tiny;
            Rect header = new Rect(inner.x, inner.y, inner.width, HeaderHeight);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(header.x + 2f, header.y, header.width - 30f, header.height),
                "Body: " + pawn.health.summaryHealth.SummaryHealthPercent.ToStringPercent());
            Text.Anchor = TextAnchor.UpperLeft;
            Rect toggle = new Rect(header.xMax - 24f, header.y + 2f, 22f, 20f);
            if (Widgets.ButtonText(toggle, s.bodyHealthMinimised ? "+" : "-", true, false))
            {
                s.bodyHealthMinimised = !s.bodyHealthMinimised;
                RimWorldReplicaHudEditorMod.Save();
            }
            TooltipHandler.TipRegion(toggle, s.bodyHealthMinimised ? "Show the body picture" : "Minimise");
            if (s.bodyHealthMinimised)
            {
                Text.Font = GameFont.Small;
                return;
            }

            var zones = Zones(pawn);
            Rect pic = new Rect(inner.x + (inner.width - 120f) / 2f, header.yMax + 4f, 120f, 190f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 6f);
            for (int i = 0; i < ZoneRects.Length; i++)
            {
                ZoneInfo z = zones[i];
                Rect zr = new Rect(pic.x + ZoneRects[i].x, pic.y + ZoneRects[i].y, ZoneRects[i].width, ZoneRects[i].height);
                Color c = z.parts == 0 ? new Color(0.25f, 0.25f, 0.25f, 0.5f)
                    : z.anyMissing && z.worst <= 0f ? new Color(0.12f, 0.12f, 0.12f)
                    : HealthColour(z.worst);
                Widgets.DrawBoxSolid(zr, c);
                GUI.color = z.bleeding ? new Color(1f, 0.15f, 0.1f, pulse) : new Color(0f, 0f, 0f, 0.6f);
                Widgets.DrawBox(zr, z.bleeding ? 2 : 1);
                GUI.color = Color.white;
                if (Mouse.IsOver(zr))
                {
                    Widgets.DrawHighlight(zr);
                    TooltipHandler.TipRegion(zr, z.Tip(ZoneNames[i]));
                }
            }

            // Conditions on the whole body (no part).
            float y = pic.yMax + 6f;
            List<Hediff> whole = pawn.health.hediffSet.hediffs.Where(h => h.Visible && h.Part == null).ToList();
            foreach (Hediff h in whole.Take(4))
            {
                Rect line = new Rect(inner.x + 2f, y, inner.width - 4f, 16f);
                GUI.color = h.LabelColor;
                Widgets.Label(line, h.LabelCap.Truncate(line.width));
                GUI.color = Color.white;
                TooltipHandler.TipRegion(line, h.GetTooltip(pawn, false));
                y += 16f;
            }
            if (whole.Count > 4)
            {
                GUI.color = Color.gray;
                Widgets.Label(new Rect(inner.x + 2f, y, inner.width - 4f, 16f), "+" + (whole.Count - 4) + " more");
                GUI.color = Color.white;
            }
            Text.Font = GameFont.Small;
        }

        private static Color HealthColour(float f)
        {
            return f >= 0.5f
                ? Color.Lerp(new Color(0.85f, 0.75f, 0.2f), new Color(0.3f, 0.7f, 0.3f), (f - 0.5f) * 2f)
                : Color.Lerp(new Color(0.8f, 0.15f, 0.1f), new Color(0.85f, 0.75f, 0.2f), f * 2f);
        }

        private class ZoneInfo
        {
            public int parts;
            public float worst = 1f;
            public bool anyMissing, bleeding;
            public List<string> notes = new List<string>();

            public string Tip(string name)
            {
                string head = name + (parts > 0 ? ": " + worst.ToStringPercent() + " at worst" : "");
                return notes.Count == 0 ? head + "\nNo injuries." : head + "\n\n" + string.Join("\n", notes.Distinct());
            }
        }

        private static ZoneInfo[] Zones(Pawn pawn)
        {
            var result = new ZoneInfo[6];
            for (int i = 0; i < 6; i++) result[i] = new ZoneInfo();
            HediffSet set = pawn.health.hediffSet;
            foreach (BodyPartRecord part in pawn.RaceProps.body.AllParts)
            {
                ZoneInfo z = result[(int)ZoneOf(part)];
                z.parts++;
                if (set.PartIsMissing(part))
                {
                    z.anyMissing = true;
                    if (part.parent == null || !set.PartIsMissing(part.parent))
                    {
                        z.worst = 0f;
                        z.notes.Add(part.LabelCap + ": missing");
                    }
                    continue;
                }
                float max = part.def.GetMaxHealth(pawn);
                if (max > 0f) z.worst = Mathf.Min(z.worst, set.GetPartHealth(part) / max);
            }
            foreach (Hediff h in set.hediffs)
            {
                if (!h.Visible || h.Part == null || h is Hediff_MissingPart) continue;
                ZoneInfo z = result[(int)ZoneOf(h.Part)];
                if (h.Bleeding) z.bleeding = true;
                z.notes.Add(h.Part.LabelCap + ": " + h.LabelCap + (h.Bleeding ? " (bleeding)" : ""));
            }
            return result;
        }

        private static readonly string[] HeadWords = { "head", "skull", "brain", "eye", "ear", "nose", "jaw", "tongue", "neck", "beak", "antenna", "horn", "tusk", "mouth", "face" };
        private static readonly string[] ArmWords = { "arm", "hand", "finger", "shoulder", "clavicle", "humerus", "radius", "wing", "claw" };
        private static readonly string[] LegWords = { "leg", "foot", "toe", "femur", "tibia", "paw", "hoof" };

        private static Zone ZoneOf(BodyPartRecord part)
        {
            // Walk up to the outermost part that names a zone, so organs inside the head count as head.
            for (BodyPartRecord p = part; p != null; p = p.parent)
            {
                string name = (p.def.defName + " " + p.Label).ToLowerInvariant();
                bool left = name.Contains("left") || name.Contains("front left") || p.Label.ToLowerInvariant().StartsWith("left");
                if (HeadWords.Any(name.Contains)) return Zone.Head;
                if (ArmWords.Any(name.Contains)) return left ? Zone.LeftArm : Zone.RightArm;
                if (LegWords.Any(name.Contains))
                {
                    // Four-legged animals: front legs go in the arm slots.
                    if (name.Contains("front")) return left ? Zone.LeftArm : Zone.RightArm;
                    return left ? Zone.LeftLeg : Zone.RightLeg;
                }
            }
            return Zone.Torso;
        }
    }
}
