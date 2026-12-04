using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplicaHudEditor
{
    // The sky dial: a round window on the sky showing the sun and moon moving through the day
    // (sunrise on the left, noon at the top, sunset on the right), the sky colour, stars at night,
    // a weather picture (cloud, rain, storm, snow, fog, heat, cold), and the temperature, time and
    // date underneath. Hover it for the details. Movable and resizable in HUD edit mode.
    public static class SkyDial
    {
        public const float Width = 150f;
        public const float DialSize = 128f;
        public const float Height = DialSize + 66f;

        private enum Sky { Clear, Cloudy, Rain, Thunder, DryThunder, Snow, Fog, Dust }

        private static Texture2D disc, halfDisc, ring, glow;

        private static Texture2D Disc => disc ?? (disc = MakeCircle(128, 0f, 1f, false));
        private static Texture2D HalfDisc => halfDisc ?? (halfDisc = MakeCircle(128, 0f, 1f, true));
        private static Texture2D Ring => ring ?? (ring = MakeCircle(128, 0.9f, 1f, false));
        private static Texture2D Glow => glow ?? (glow = MakeGlow(64));

        // A soft-edged white circle (or ring, or lower half), drawn tinted.
        private static Texture2D MakeCircle(int n, float inner, float outer, bool lowerHalf)
        {
            var t = new Texture2D(n, n, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float c = (n - 1) / 2f;
            float edge = 1.5f / c;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((outer - d) / edge);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) / edge);
                    // Texture rows count up from the bottom, so the lower half has y below the centre.
                    if (lowerHalf) a *= Mathf.Clamp01((c - y) / 1.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeGlow(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float c = (n - 1) / 2f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            t.Apply();
            return t;
        }

        public static Rect HomeRect => new Rect(UI.screenWidth - 200f - Width - 8f, UI.screenHeight - 35f - Height - 6f, Width, Height);

        public static bool Active(UiSettings s) => s.skyDial;

        public static void OnGUI()
        {
            UiSettings s = RimWorldReplicaHudEditorMod.Settings;
            Map map = Find.CurrentMap;
            if (!s.skyDial || map == null || Find.UIRoot.screenshotMode.FiltersCurrentEvent) return;
            if (!Hud.Begin(Hud.SkyDialKey, out Matrix4x4? state)) return;
            try
            {
                Draw(HomeRect, map);
            }
            finally
            {
                Hud.End(state);
            }
        }

        private static void Draw(Rect r, Map map)
        {
            Theme.DrawHudPanel(r);
            float hour = GenLocalDate.HourFloat(map);
            float glowNow = map.skyManager.CurSkyGlow;
            WeatherDef weather = map.weatherManager.curWeather;
            float outdoor = map.mapTemperature.OutdoorTemp;
            Sky sky = Classify(weather, outdoor);
            float cloudiness = sky == Sky.Clear ? 0f : sky == Sky.Cloudy || sky == Sky.Fog || sky == Sky.Dust ? 0.45f : 0.65f;

            Vector2 c = new Vector2(r.center.x, r.y + 6f + DialSize / 2f);
            float R = DialSize / 2f - 4f;
            Rect dial = new Rect(c.x - R, c.y - R, R * 2f, R * 2f);

            // Sky
            Color skyCol = SkyColour(glowNow);
            skyCol = Color.Lerp(skyCol, new Color(0.45f, 0.47f, 0.5f) * Mathf.Max(0.25f, glowNow), cloudiness);
            if (Condition(map, "ToxicFallout")) skyCol = Color.Lerp(skyCol, new Color(0.35f, 0.6f, 0.15f), 0.4f);
            if (Condition(map, "VolcanicWinter")) skyCol = Color.Lerp(skyCol, new Color(0.3f, 0.28f, 0.27f), 0.45f);
            Tint(dial, Disc, skyCol);
            // A lighter band near the horizon.
            Tint(new Rect(dial.x, c.y - R * 0.45f, dial.width, R * 0.45f), Theme.GradDown, new Color(1f, 1f, 1f, 0.12f * Mathf.Max(0.3f, glowNow)));

            // Stars at night, fading with daylight and cloud.
            float starA = Mathf.Clamp01(1f - glowNow * 2.2f) * (1f - cloudiness);
            if (starA > 0.02f)
            {
                foreach (Vector2 p in Stars)
                {
                    float tw = 0.6f + 0.4f * Mathf.Sin(Time.realtimeSinceStartup * 2f + p.x * 13f);
                    Widgets.DrawBoxSolid(new Rect(c.x + p.x * R - 1f, c.y + p.y * R - 1f, 2f, 2f), new Color(1f, 1f, 0.9f, starA * tw));
                }
            }
            if (Condition(map, "Aurora"))
            {
                for (int i = 0; i < 3; i++)
                {
                    float wob = Mathf.Sin(Time.realtimeSinceStartup * 0.8f + i) * 4f;
                    Tint(new Rect(c.x - R * 0.7f, c.y - R * (0.75f - i * 0.12f) + wob, R * 1.4f, 6f), Glow,
                        i % 2 == 0 ? new Color(0.4f, 1f, 0.6f, 0.45f) : new Color(1f, 0.5f, 0.9f, 0.35f));
                }
            }

            // Sun and moon on their path: angle 0 at the top (noon), clockwise.
            float orbit = R * 0.72f;
            float theta = (hour - 12f) / 24f * Mathf.PI * 2f;
            Vector2 sun = c + new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta)) * orbit;
            Vector2 moon = c - (sun - c);
            bool eclipse = Condition(map, "Eclipse");
            Tint(Centered(sun, 34f), Glow, new Color(1f, 0.85f, 0.4f, eclipse ? 0.15f : 0.55f * (1f - cloudiness * 0.7f)));
            Tint(Centered(sun, 15f), Disc, eclipse ? new Color(0.15f, 0.15f, 0.18f) : new Color(1f, 0.9f, 0.45f));
            if (eclipse) Tint(Centered(sun, 17f), Ring, new Color(1f, 0.85f, 0.5f));
            Tint(Centered(moon, 13f), Disc, new Color(0.92f, 0.93f, 0.85f, 1f - cloudiness * 0.5f));
            Tint(Centered(moon + new Vector2(4f, -2f), 12f), Disc, skyCol);

            // Ground: the lower half, hiding the sun or moon once set.
            Color ground = map.snowGrid.GetDepth(map.Center) > 0.25f
                ? new Color(0.75f, 0.78f, 0.82f) : new Color(0.17f, 0.22f, 0.12f);
            ground *= Mathf.Lerp(0.35f, 1f, glowNow);
            ground.a = 1f;
            Tint(dial, HalfDisc, ground);
            Widgets.DrawBoxSolid(new Rect(dial.x + 3f, c.y - 0.5f, dial.width - 6f, 1f), new Color(0f, 0f, 0f, 0.35f));

            // Weather picture over the sky.
            Vector2 icon = new Vector2(c.x, c.y - R * 0.3f);
            DrawWeather(sky, icon, 34f, glowNow, map);
            if (Condition(map, "HeatWave") || outdoor >= 38f) Heat(new Vector2(c.x + R * 0.45f, c.y + R * 0.45f), 18f);
            if (Condition(map, "ColdSnap") || outdoor <= -15f) Snowflake(new Vector2(c.x - R * 0.45f, c.y + R * 0.45f), 16f, new Color(0.75f, 0.9f, 1f));

            // Rim with hour marks.
            Tint(dial.ExpandedBy(2f), Ring, Theme.On ? Theme.S.hudStyle.border : new Color(0.6f, 0.62f, 0.65f));
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(1f, 1f, 1f, 0.75f);
            Mark(c, R - 9f, 12f, "12");
            Mark(c, R - 9f, 18f, "18");
            Mark(c, R - 9f, 6f, "6");
            GUI.color = Color.white;

            // Readouts underneath.
            float y = r.y + DialSize + 8f;
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperCenter;
            GUI.color = TempColour(outdoor);
            Widgets.Label(new Rect(r.x, y - 4f, r.width, 30f), outdoor.ToStringTemperature("F0"));
            GUI.color = Color.white;
            Text.Font = GameFont.Tiny;
            string weatherLabel = weather != null ? weather.LabelCap.ToString() : "";
            Widgets.Label(new Rect(r.x + 2f, y + 24f, r.width - 4f, 18f),
                (weatherLabel + " · " + Mathf.FloorToInt(hour) + "h").Truncate(r.width - 4f));
            Vector2 longLat = Find.WorldGrid.LongLatOf(map.Tile);
            Widgets.Label(new Rect(r.x + 2f, y + 40f, r.width - 4f, 18f),
                GenDate.DateFullStringAt(Find.TickManager.TicksAbs, longLat).Truncate(r.width - 4f));
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            if (Mouse.IsOver(r)) TooltipHandler.TipRegion(r, () => Tip(map, hour, glowNow, outdoor), 0x534B5944);
        }

        private static readonly Vector2[] Stars =
        {
            new Vector2(-0.55f, -0.35f), new Vector2(-0.3f, -0.62f), new Vector2(0.05f, -0.78f), new Vector2(0.38f, -0.55f),
            new Vector2(0.6f, -0.25f), new Vector2(-0.12f, -0.4f), new Vector2(0.2f, -0.2f), new Vector2(-0.7f, -0.12f),
            new Vector2(0.48f, -0.78f), new Vector2(-0.45f, -0.75f), new Vector2(0.75f, -0.45f), new Vector2(-0.2f, -0.15f),
        };

        private static string Tip(Map map, float hour, float glow, float outdoor)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Time: " + Mathf.FloorToInt(hour) + "h" + (hour % 1f * 60f).ToString("00") + "   Daylight: " + glow.ToStringPercent());
            WeatherDef w = map.weatherManager.curWeather;
            if (w != null)
            {
                sb.AppendLine("Weather: " + w.LabelCap);
                if (!w.description.NullOrEmpty()) sb.AppendLine(w.description.CapitalizeFirst());
            }
            sb.AppendLine("Outdoors: " + outdoor.ToStringTemperature("F0"));
            string here = ReadoutsPatch.MouseTemperature();
            if (!here.NullOrEmpty()) sb.AppendLine("Under the mouse: " + here);
            sb.AppendLine("Wind: " + map.windManager.WindSpeed.ToStringPercent());
            List<GameCondition> conds = map.gameConditionManager.ActiveConditions;
            if (conds.Count > 0)
            {
                sb.AppendLine();
                foreach (GameCondition gc in conds)
                {
                    sb.AppendLine(gc.LabelCap + (gc.Permanent ? "" : " (" + gc.TicksLeft.ToStringTicksToPeriod() + " left)"));
                }
            }
            return sb.ToString().TrimEnd();
        }

        private static bool Condition(Map map, string defName)
        {
            GameConditionDef def = DefDatabase<GameConditionDef>.GetNamedSilentFail(defName);
            return def != null && map.gameConditionManager.ConditionIsActive(def);
        }

        private static Sky Classify(WeatherDef w, float temp)
        {
            if (w == null) return Sky.Clear;
            string n = w.defName.ToLowerInvariant();
            if (w.sandRate > 0f || n.Contains("dust") || n.Contains("sand")) return Sky.Dust;
            if (n.Contains("drythunder")) return Sky.DryThunder;
            if (w.snowRate > 0f && (w.rainRate <= 0f || temp < 0f)) return Sky.Snow;
            if (w.rainRate > 0f) return n.Contains("thunder") ? Sky.Thunder : Sky.Rain;
            if (n.Contains("fog")) return Sky.Fog;
            if (n.Contains("clear")) return Sky.Clear;
            return Sky.Cloudy;
        }

        public static Color SkyColour(float glow)
        {
            Color night = new Color(0.04f, 0.06f, 0.18f), dawn = new Color(0.85f, 0.45f, 0.3f), day = new Color(0.36f, 0.6f, 0.92f);
            if (glow < 0.4f) return Color.Lerp(night, dawn, glow / 0.4f);
            return Color.Lerp(dawn, day, Mathf.Clamp01((glow - 0.4f) / 0.35f));
        }

        private static Color TempColour(float t)
        {
            if (t <= 0f) return Color.Lerp(new Color(0.55f, 0.75f, 1f), new Color(0.85f, 0.95f, 1f), Mathf.InverseLerp(-30f, 0f, t));
            if (t <= 25f) return Color.Lerp(new Color(0.85f, 0.95f, 1f), new Color(1f, 0.95f, 0.75f), t / 25f);
            return Color.Lerp(new Color(1f, 0.95f, 0.75f), new Color(1f, 0.45f, 0.3f), Mathf.InverseLerp(25f, 45f, t));
        }

        // ---- Drawing helpers ----

        private static Rect Centered(Vector2 c, float size) => new Rect(c.x - size / 2f, c.y - size / 2f, size, size);

        private static void Tint(Rect r, Texture2D t, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        private static void Mark(Vector2 c, float radius, float hour, string label)
        {
            float th = (hour - 12f) / 24f * Mathf.PI * 2f;
            Vector2 p = c + new Vector2(Mathf.Sin(th), -Mathf.Cos(th)) * radius;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(new Rect(p.x - 10f, p.y - 8f, 20f, 16f), label);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void Cloud(Vector2 c, float s, Color col)
        {
            Tint(Centered(c + new Vector2(-s * 0.24f, s * 0.06f), s * 0.46f), Disc, col);
            Tint(Centered(c + new Vector2(s * 0.02f, -s * 0.1f), s * 0.6f), Disc, col);
            Tint(Centered(c + new Vector2(s * 0.27f, s * 0.07f), s * 0.42f), Disc, col);
            Widgets.DrawBoxSolid(new Rect(c.x - s * 0.24f, c.y + s * 0.02f, s * 0.52f, s * 0.26f), col);
        }

        private static void DrawWeather(Sky sky, Vector2 c, float s, float glow, Map map)
        {
            Color light = Color.Lerp(new Color(0.6f, 0.62f, 0.68f), new Color(0.97f, 0.97f, 1f), Mathf.Max(0.35f, glow));
            Color dark = Color.Lerp(new Color(0.3f, 0.31f, 0.36f), new Color(0.55f, 0.57f, 0.62f), glow);
            switch (sky)
            {
                case Sky.Clear:
                    break;
                case Sky.Cloudy:
                    Cloud(c + new Vector2(s * 0.25f, -s * 0.1f), s * 0.7f, dark);
                    Cloud(c, s, light);
                    break;
                case Sky.Rain:
                    Cloud(c, s, dark);
                    Drops(c, s, new Color(0.45f, 0.7f, 1f), false);
                    break;
                case Sky.Thunder:
                    Cloud(c, s, dark * 0.8f);
                    Drops(c, s, new Color(0.45f, 0.7f, 1f), false);
                    Bolt(c + new Vector2(s * 0.05f, s * 0.25f), s * 0.5f);
                    break;
                case Sky.DryThunder:
                    Cloud(c, s, dark * 0.8f);
                    Bolt(c + new Vector2(s * 0.05f, s * 0.25f), s * 0.5f);
                    break;
                case Sky.Snow:
                    Cloud(c, s, light);
                    Drops(c, s, Color.white, true);
                    break;
                case Sky.Fog:
                case Sky.Dust:
                    Color f = sky == Sky.Dust ? new Color(0.8f, 0.65f, 0.45f, 0.9f) : new Color(0.85f, 0.87f, 0.9f, 0.85f);
                    for (int i = 0; i < 3; i++)
                    {
                        float off = (i % 2 == 0 ? -1f : 1f) * s * 0.08f;
                        Widgets.DrawLine(c + new Vector2(-s * 0.45f + off, s * (-0.15f + i * 0.17f)), c + new Vector2(s * 0.45f + off, s * (-0.15f + i * 0.17f)), f, 1.4f);
                    }
                    break;
            }
        }

        private static void Drops(Vector2 c, float s, Color col, bool snow)
        {
            float t = Time.realtimeSinceStartup;
            for (int i = 0; i < 3; i++)
            {
                float x = c.x + (i - 1) * s * 0.26f;
                float phase = (t * (snow ? 0.6f : 1.5f) + i * 0.33f) % 1f;
                float y = c.y + s * 0.35f + phase * s * 0.3f;
                Color fade = new Color(col.r, col.g, col.b, col.a * (1f - phase));
                if (snow)
                {
                    Tint(Centered(new Vector2(x + Mathf.Sin(t * 2f + i) * 2f, y), 4f), Disc, fade);
                }
                else
                {
                    Widgets.DrawLine(new Vector2(x, y), new Vector2(x - 3f, y + 7f), fade, 1f);
                }
            }
        }

        private static void Bolt(Vector2 top, float len)
        {
            Color y = new Color(1f, 0.9f, 0.3f);
            Vector2 a = top, b = top + new Vector2(-len * 0.25f, len * 0.45f), c = b + new Vector2(len * 0.3f, 0f), d = c + new Vector2(-len * 0.25f, len * 0.55f);
            Widgets.DrawLine(a, b, y, 1.2f);
            Widgets.DrawLine(b, c, y, 1.2f);
            Widgets.DrawLine(c, d, y, 1.2f);
        }

        private static void Heat(Vector2 c, float s)
        {
            Color col = new Color(1f, 0.45f, 0.2f, 0.9f);
            float t = Time.realtimeSinceStartup * 3f;
            for (int i = 0; i < 3; i++)
            {
                float x = c.x + (i - 1) * s * 0.35f;
                Vector2 prev = new Vector2(x, c.y + s * 0.5f);
                for (int k = 1; k <= 6; k++)
                {
                    float yy = c.y + s * 0.5f - k * s / 6f;
                    Vector2 p = new Vector2(x + Mathf.Sin(k * 1.3f + t + i) * s * 0.08f, yy);
                    Widgets.DrawLine(prev, p, col, 0.8f);
                    prev = p;
                }
            }
        }

        private static void Snowflake(Vector2 c, float s, Color col)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * 0.5f;
                Widgets.DrawLine(c - d, c + d, col, 0.8f);
            }
        }
    }

    [HarmonyPatch(typeof(MapInterface), nameof(MapInterface.MapInterfaceOnGUI_BeforeMainTabs))]
    public static class SkyDialHook
    {
        public static void Postfix()
        {
            if (Current.ProgramState != ProgramState.Playing || Event.current.type == EventType.Layout) return;
            SkyDial.OnGUI();
        }
    }
}
