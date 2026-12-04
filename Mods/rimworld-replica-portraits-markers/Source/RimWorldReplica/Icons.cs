using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Icons for the settings buttons, borrowed from the game's own art. Loaded on first use.
    public static class Icons
    {
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Tex(string path)
        {
            if (!cache.TryGetValue(path, out Texture2D tex))
            {
                tex = ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? TexButton.Info;
                cache[path] = tex;
            }
            return tex;
        }

        // The texture at this path, or null if the game doesn't have it.
        public static Texture2D TryTex(string path)
        {
            Texture2D tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
            return tex == BaseContent.BadTex ? null : tex;
        }

        // Marker icon keys: "tex:<texture path>" or "def:<ThingDef name>".
        public static Texture2D FromKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return TexButton.Info;
            if (key.StartsWith("def:")) return Thing(key.Substring(4));
            if (key.StartsWith("tex:")) return Tex(key.Substring(4));
            return Tex(key);
        }

        private static Texture2D circle;

        // A soft-edged white circle, made once, for marker backgrounds.
        public static Texture2D Circle
        {
            get
            {
                if (circle == null)
                {
                    const int size = 64;
                    circle = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    float r = size / 2f;
                    var pixels = new Color32[size * size];
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                            byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                            pixels[y * size + x] = new Color32(255, 255, 255, a);
                        }
                    }
                    circle.SetPixels32(pixels);
                    circle.Apply();
                }
                return circle;
            }
        }

        public const string LibraryPath = "Replica/Icons/";
        private static List<string> library;

        // Names of the bundled game-icons.net icons (Textures/Replica/Icons/*.png in this mod).
        public static List<string> Library
        {
            get
            {
                if (library == null)
                {
                    library = new List<string>();
                    string dir = System.IO.Path.Combine(RimWorldReplicaMod.Instance.Content.RootDir, "Textures", "Replica", "Icons");
                    if (System.IO.Directory.Exists(dir))
                    {
                        foreach (string file in System.IO.Directory.GetFiles(dir, "*.png"))
                        {
                            library.Add(System.IO.Path.GetFileNameWithoutExtension(file));
                        }
                    }
                    library.Sort();
                }
                return library;
            }
        }

        public static string LibraryKey(string name) => "tex:" + LibraryPath + name;

        // Game textures offered as marker symbols (only the ones that exist are shown).
        public static readonly string[] SymbolPaths =
        {
            "UI/Icons/ColonistBar/Inspired", "UI/Icons/ColonistBar/Sleeping", "UI/Icons/ColonistBar/Idle",
            "UI/Icons/ColonistBar/Attacking", "UI/Icons/ColonistBar/Fleeing", "UI/Icons/ColonistBar/Burning",
            "UI/Icons/ColonistBar/MedicalRest", "UI/Icons/ColonistBar/FormingCaravan",
            "UI/Icons/ColonistBar/MentalStateNonAggro", "UI/Icons/ColonistBar/MentalStateAggro",
            "UI/Commands/Draft", "UI/Commands/Attack", "UI/Commands/AttackMelee", "UI/Commands/SquadAttack",
            "UI/Commands/FireAtWill", "UI/Commands/HoldOpen", "UI/Commands/GatherSpotActive", "UI/Commands/Install",
            "UI/Commands/ReleaseAnimals", "UI/Commands/DesirePower", "UI/Commands/ViewQuest", "UI/Commands/Vent",
            "UI/Commands/PauseCaravan", "UI/Commands/DropCarriedPawn",
            "UI/Designators/Hunt", "UI/Designators/Tame", "UI/Designators/Slaughter", "UI/Designators/Mine",
            "UI/Designators/Deconstruct", "UI/Designators/CutPlants", "UI/Designators/Harvest", "UI/Designators/Haul",
            "UI/Designators/Strip", "UI/Designators/Claim", "UI/Designators/Uninstall", "UI/Designators/Open",
            "UI/Designators/ForbidOn", "UI/Designators/ForbidOff", "UI/Designators/Cancel", "UI/Designators/ReplantTree",
            "UI/Designators/RearmTrap", "UI/Designators/Smooth", "UI/Designators/Paint",
            "UI/Buttons/InfoButton", "UI/Buttons/Rename", "UI/Buttons/Banish", "UI/Buttons/Execute",
            "UI/Buttons/Dismiss", "UI/Buttons/Plus", "UI/Buttons/Minus", "UI/Buttons/Suspend", "UI/Buttons/Copy",
            "UI/Buttons/Paste", "UI/Buttons/Drop", "UI/Buttons/Ingest", "UI/Buttons/Infinity", "UI/Buttons/Renounce",
            "UI/Buttons/ShowZones", "UI/Buttons/ShowBeauty", "UI/Buttons/ShowRoomStats", "UI/Buttons/ShowColonistBar",
            "UI/Buttons/ShowRoofOverlay", "UI/Buttons/AutoHomeArea", "UI/Buttons/AutoRebuild",
            "UI/Buttons/ShowFertilityOverlay", "UI/Buttons/ToggleHeatOverlay", "UI/Buttons/OpenStatsReport",
            "UI/Buttons/OpenCodex", "UI/Buttons/ShowLearningHelper", "UI/Buttons/LockNorthUp",
            "UI/Widgets/NextArrow", "UI/Widgets/CloseX", "UI/Widgets/Search",
            "UI/HeroArt/WebIcons/Book", "UI/HeroArt/WebIcons/Soundtrack", "UI/HeroArt/WebIcons/Wiki",
        };

        public static Texture2D Thing(string defName, string fallbackPath = null)
        {
            string key = "def:" + defName;
            if (!cache.TryGetValue(key, out Texture2D tex))
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                tex = def?.uiIcon;
                if (tex == null || tex == BaseContent.BadTex)
                {
                    tex = fallbackPath != null ? Tex(fallbackPath) : TexButton.Info;
                }
                cache[key] = tex;
            }
            return tex;
        }

        public static Texture2D Bar => Tex("UI/Buttons/ShowColonistBar");
        public static Texture2D Mood => Tex("UI/Icons/ColonistBar/Inspired");
        public static Texture2D MoodBreak => Tex("UI/Icons/ColonistBar/MentalStateNonAggro");
        public static Texture2D Rest => Tex("UI/Icons/ColonistBar/Sleeping");
        public static Texture2D Idle => Tex("UI/Icons/ColonistBar/Idle");
        public static Texture2D Medical => Tex("UI/Icons/ColonistBar/MedicalRest");
        public static Texture2D Attack => Tex("UI/Icons/ColonistBar/Attacking");
        public static Texture2D Label => Tex("UI/Buttons/Rename");
        public static Texture2D Split => Tex("UI/Buttons/Copy");
        public static Texture2D Stats => Tex("UI/Buttons/OpenStatsReport");
        public static Texture2D Room => Tex("UI/Buttons/ShowRoomStats");
        public static Texture2D Beauty => Tex("UI/Buttons/ShowBeauty");
        public static Texture2D Food => Thing("MealSimple");
        public static Texture2D Medicine => Thing("MedicineIndustrial");
        public static Texture2D Energy => Thing("Battery", "UI/Buttons/ShowRoomStats");
        public static Texture2D Joy => Thing("ChessTable", "UI/Icons/ColonistBar/Idle");
        public static Texture2D Lamp => Thing("StandingLamp", "UI/Buttons/ShowBeauty");
        public static Texture2D Work => Thing("Steel");
        public static Texture2D Helmet => Thing("Apparel_SimpleHelmet");
        public static Texture2D Shirt => Thing("Apparel_BasicShirt");
        public static Texture2D Animal => Thing("Kibble");
        public static Texture2D Mech => Thing("MechanoidPlates", "UI/Buttons/ShowRoomStats");
        public static Texture2D Box => Thing("WoodLog");
        public static Texture2D Caravan => TryTex("UI/Commands/FormCaravan") ?? Thing("Pemmican", "UI/Buttons/ShowRoomStats");
    }
}
