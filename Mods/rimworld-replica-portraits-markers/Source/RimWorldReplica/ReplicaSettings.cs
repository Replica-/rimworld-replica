using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    public enum PawnKind { Colonist, Animal, Mech }
    public enum BarSide { Left, Right, Bottom, Top }
    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }
    public enum NeedBar { Mood, Food, Rest, Energy, Recreation, Health }
    public enum MoodLevel { Extreme, Major, Minor, Content, Happy }
    public enum WeaponShow { GameSetting, Never, WhenDrafted, Always }
    public enum WeaponPlace { Below, Above, OutsideLeft, OutsideRight, TopLeft, TopRight, BottomLeft, BottomRight, Centre }
    public enum IconBackground { None, Square, Circle }

    // How a portrait is framed: camera position, zoom, facing and what is rendered.
    public class Framing : IExposable
    {
        public float zoom;
        public float offsetX;
        public float offsetZ;
        public int facing; // Rot4 index: 0 north, 1 east, 2 south, 3 west
        public bool headgear = true;
        public bool clothes = true;

        public Framing() { }

        public Framing(float zoom, float offsetZ)
        {
            this.zoom = zoom;
            this.offsetZ = offsetZ;
            facing = 2;
        }

        public static Framing DefaultFor(PawnKind kind)
        {
            switch (kind)
            {
                case PawnKind.Animal: return new Framing(1.1f, 0.15f);
                case PawnKind.Mech: return new Framing(1.1f, 0.2f);
                default: return new Framing(1.28205f, 0.3f); // the game's own values
            }
        }

        public void CopyFrom(Framing other)
        {
            zoom = other.zoom;
            offsetX = other.offsetX;
            offsetZ = other.offsetZ;
            facing = other.facing;
            headgear = other.headgear;
            clothes = other.clothes;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref zoom, "zoom", 1.28205f);
            Scribe_Values.Look(ref offsetX, "offsetX", 0f);
            Scribe_Values.Look(ref offsetZ, "offsetZ", 0.3f);
            Scribe_Values.Look(ref facing, "facing", 2);
            Scribe_Values.Look(ref headgear, "headgear", true);
            Scribe_Values.Look(ref clothes, "clothes", true);
        }
    }

    public class ReplicaSettings : ModSettings
    {
        // --- Colonist bar groups (mechs / animals) ---
        public bool showMechs = true;
        public bool showAnimals = true;
        public bool onlyNamedAnimals = false;
        public bool showBelow = false;
        public int belowColumns = 0; // 0 = as many as fit on screen
        public int belowRows = 0;    // 0 = no limit

        // --- Colonist bar size and layout (all 0 = the game's own layout) ---
        public float portraitSize = 0f; // 0 = automatic, otherwise a fixed scale (1 = normal)
        public int colonistColumns = 0; // 0 = as many as fit on screen
        public int colonistRows = 0;    // 0 = automatic

        // --- Portrait framing, per kind of pawn ---
        public Framing colonistFraming = Framing.DefaultFor(PawnKind.Colonist);
        public Framing animalFraming = Framing.DefaultFor(PawnKind.Animal);
        public Framing mechFraming = Framing.DefaultFor(PawnKind.Mech);

        // --- Game's own portrait parts ---
        public bool showLabel = true;
        public bool showStatusIcons = true;
        public bool showMoodGlow = true;
        public float backgroundOpacity = 1f;
        public float groupFrameOpacity = 0.4f;               // the game's value
        public Color groupFrameColour = new Color(0.5f, 0.5f, 0.5f); // the game's grey

        // --- Need bars ---
        public bool[] barOn = { true, true, true, true, false, false };
        public Color[] barColor =
        {
            new Color(0.35f, 0.85f, 0.45f), // mood
            new Color(0.95f, 0.70f, 0.25f), // food
            new Color(0.40f, 0.60f, 1.00f), // rest
            new Color(0.95f, 0.90f, 0.30f), // energy (mechs)
            new Color(0.75f, 0.50f, 1.00f), // recreation
            new Color(0.95f, 0.35f, 0.35f), // health
        };
        public BarSide barSide = BarSide.Left;
        public bool barsOutside = false;
        public float barThickness = 4f;
        public float barOpacity = 0.9f;
        public bool moodBarUsesMoodColours = true;

        // --- Colour-coded mood (fill behind the portrait) ---
        public bool colourMood = true;
        public float moodFillOpacity = 0.45f;
        public Color[] moodColor =
        {
            new Color(0.85f, 0.15f, 0.15f), // extreme break risk
            new Color(0.95f, 0.50f, 0.15f), // major break risk
            new Color(0.95f, 0.85f, 0.25f), // minor break risk
            new Color(0.45f, 0.75f, 0.45f), // content
            new Color(0.30f, 0.70f, 0.95f), // happy
        };
        public float happyAbove = 0.75f;

        // --- Work target and lighting ---
        public bool showWorkTarget = true;
        public Corner workTargetCorner = Corner.TopRight;
        public float workTargetSize = 0.4f;
        public bool splitWithTargetPawn = true;
        public bool darkenInDarkness = true;
        public float darknessStrength = 0.6f;

        // --- Weapon icon ---
        public WeaponShow weaponShow = WeaponShow.GameSetting;
        public WeaponPlace weaponPlace = WeaponPlace.Below;
        public float weaponSize = 0.75f;       // fraction of the portrait width (the game uses 75%)
        public float weaponOpacity = 1f;
        public float weaponOffsetX = 0f;
        public float weaponOffsetY = 0f;
        public IconBackground weaponBackground = IconBackground.None;
        public Color weaponBackgroundColour = new Color(0.1f, 0.1f, 0.1f, 0.7f);
        public bool weaponForMechs = true;

        // --- Markers ---
        public List<Marker> markers;
        public List<MarkerRule> markerRules;
        public int nextMarkerId = 1;
        public bool markersOnPortraits = true;
        public MarkerPlace portraitMarkerPlace = MarkerPlace.TopLeft;
        public float portraitMarkerSize = 0.3f; // fraction of the portrait width
        public int portraitMarkerMax = 3;
        public bool portraitMarkerVertical = false;
        public float portraitMarkerOffsetX = 0f; // fraction of the portrait width
        public float portraitMarkerOffsetY = 0f;
        public bool markersOnPawns = true;
        public PawnMarkerPlace pawnMarkerPlace = PawnMarkerPlace.Above;
        public bool pawnMarkerVertical = false;
        public float pawnMarkerSize = 0.45f;     // in map cells
        public float pawnMarkerHeight = 0.9f;    // distance from the pawn's centre, in cells
        public bool markersOnCaravan = true;     // on the pawn rows of the Form Caravan screen
        public bool caravanSortByMarkers = true; // sort that screen's pawns by marker (list order = priority)

        public ReplicaSettings()
        {
            ResetMarkers();
        }

        public Marker MarkerById(int id)
        {
            if (markers == null) return null;
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i].id == id) return markers[i];
            }
            return null;
        }

        public Marker NewMarker(string name, string icon, Color background)
        {
            var m = new Marker { id = nextMarkerId++, name = name, icon = icon, backgroundColour = background };
            markers.Add(m);
            MarkerComponent.Version++;
            return m;
        }

        // A starter set the player can change or delete.
        public void ResetMarkers()
        {
            markers = new List<Marker>();
            markerRules = new List<MarkerRule>();
            nextMarkerId = 1;
            Color dark = new Color(0.1f, 0.1f, 0.1f, 0.85f);
            Lib("Star", "round-star", new Color(1f, 0.85f, 0.25f), dark);
            Lib("Doctor", "doctor-face", new Color(0.45f, 0.95f, 0.55f), dark);
            Lib("Fighter", "crossed-swords", new Color(1f, 0.45f, 0.4f), dark);
            Lib("Crafter", "anvil-impact", new Color(0.85f, 0.75f, 0.6f), dark);
            Lib("Cook", "chef-toque", Color.white, dark);
            Marker hungry = Lib("Hungry", "knife-fork", new Color(1f, 0.7f, 0.3f), dark);
            Marker tired = Lib("Tired", "night-sleep", new Color(0.55f, 0.7f, 1f), dark);
            Marker breakRisk = Lib("Break risk", "enrage", new Color(1f, 0.35f, 0.3f), dark);
            Marker bleeding = Lib("Bleeding", "bleeding-wound", new Color(1f, 0.25f, 0.25f), dark);
            markerRules.Add(new MarkerRule { condition = RuleCondition.FoodBelow, value = 0.25f, markerId = hungry.id });
            markerRules.Add(new MarkerRule { condition = RuleCondition.RestBelow, value = 0.2f, markerId = tired.id });
            markerRules.Add(new MarkerRule { condition = RuleCondition.BreakRisk, value = 2f, kinds = KindFilter.Colonists, markerId = breakRisk.id });
            markerRules.Add(new MarkerRule { condition = RuleCondition.Bleeding, markerId = bleeding.id });
            AddBiosculpterMarker();
            settingsVersion = CurrentSettingsVersion;
        }

        private Marker Lib(string name, string icon, Color tint, Color background)
        {
            Marker m = NewMarker(name, Icons.LibraryKey(icon), background);
            m.tint = tint;
            return m;
        }

        // Settings from before the icon library: give the starter markers their new, clearer icons
        // (only if the player hadn't already changed the icon).
        private void UpgradeStarterIcons()
        {
            var upgrades = new Dictionary<string, (string old, string icon, Color tint)>
            {
                { "Star", ("tex:UI/Icons/ColonistBar/Inspired", "round-star", new Color(1f, 0.85f, 0.25f)) },
                { "Doctor", ("def:MedicineIndustrial", "doctor-face", new Color(0.45f, 0.95f, 0.55f)) },
                { "Fighter", ("tex:UI/Commands/Attack", "crossed-swords", new Color(1f, 0.45f, 0.4f)) },
                { "Hungry", ("def:MealSimple", "knife-fork", new Color(1f, 0.7f, 0.3f)) },
                { "Tired", ("tex:UI/Icons/ColonistBar/Sleeping", "night-sleep", new Color(0.55f, 0.7f, 1f)) },
                { "Break risk", ("tex:UI/Icons/ColonistBar/MentalStateNonAggro", "enrage", new Color(1f, 0.35f, 0.3f)) },
                { "Bleeding", ("def:MedicineHerbal", "bleeding-wound", new Color(1f, 0.25f, 0.25f)) },
            };
            foreach (Marker m in markers)
            {
                if (m.name != null && upgrades.TryGetValue(m.name, out var u) && m.icon == u.old && m.tint == Color.white)
                {
                    m.icon = Icons.LibraryKey(u.icon);
                    m.tint = u.tint;
                    m.backgroundColour = new Color(0.1f, 0.1f, 0.1f, 0.85f);
                }
            }
        }

        private void AddBiosculpterMarker()
        {
            Marker pod = Lib("Biosculpting", "dna2", new Color(0.45f, 0.95f, 0.9f), new Color(0.1f, 0.1f, 0.1f, 0.85f));
            markerRules.Add(new MarkerRule { condition = RuleCondition.InBiosculpter, markerId = pod.id });
        }

        // Bumped when a new starter marker/rule is added, so existing settings get it once.
        private const int CurrentSettingsVersion = 2;
        public int settingsVersion;

        public Framing FramingFor(PawnKind kind)
        {
            switch (kind)
            {
                case PawnKind.Animal: return animalFraming;
                case PawnKind.Mech: return mechFraming;
                default: return colonistFraming;
            }
        }

        public static PawnKind KindOf(Pawn pawn)
        {
            if (pawn.RaceProps.IsMechanoid) return PawnKind.Mech;
            if (pawn.RaceProps.Humanlike) return PawnKind.Colonist;
            return PawnKind.Animal;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref showMechs, "showMechs", true);
            Scribe_Values.Look(ref showAnimals, "showAnimals", true);
            Scribe_Values.Look(ref onlyNamedAnimals, "onlyNamedAnimals", false);
            Scribe_Values.Look(ref showBelow, "showBelow", false);
            Scribe_Values.Look(ref belowColumns, "belowColumns", 0);
            Scribe_Values.Look(ref belowRows, "belowRows", 0);
            Scribe_Values.Look(ref portraitSize, "portraitSize", 0f);
            Scribe_Values.Look(ref colonistColumns, "colonistColumns", 0);
            Scribe_Values.Look(ref colonistRows, "colonistRows", 0);

            Scribe_Deep.Look(ref colonistFraming, "colonistFraming");
            Scribe_Deep.Look(ref animalFraming, "animalFraming");
            Scribe_Deep.Look(ref mechFraming, "mechFraming");

            Scribe_Values.Look(ref showLabel, "showLabel", true);
            Scribe_Values.Look(ref showStatusIcons, "showStatusIcons", true);
            Scribe_Values.Look(ref showMoodGlow, "showMoodGlow", true);
            Scribe_Values.Look(ref backgroundOpacity, "backgroundOpacity", 1f);
            Scribe_Values.Look(ref groupFrameOpacity, "groupFrameOpacity", 0.4f);
            Scribe_Values.Look(ref groupFrameColour, "groupFrameColour", new Color(0.5f, 0.5f, 0.5f));

            for (int i = 0; i < barOn.Length; i++)
            {
                Scribe_Values.Look(ref barOn[i], "barOn" + (NeedBar)i, barOn[i]);
                Scribe_Values.Look(ref barColor[i], "barColor" + (NeedBar)i, barColor[i]);
            }
            Scribe_Values.Look(ref barSide, "barSide", BarSide.Left);
            Scribe_Values.Look(ref barsOutside, "barsOutside", false);
            Scribe_Values.Look(ref barThickness, "barThickness", 4f);
            Scribe_Values.Look(ref barOpacity, "barOpacity", 0.9f);
            Scribe_Values.Look(ref moodBarUsesMoodColours, "moodBarUsesMoodColours", true);

            Scribe_Values.Look(ref colourMood, "colourMood", true);
            Scribe_Values.Look(ref moodFillOpacity, "moodFillOpacity", 0.45f);
            for (int i = 0; i < moodColor.Length; i++)
            {
                Scribe_Values.Look(ref moodColor[i], "moodColor" + (MoodLevel)i, moodColor[i]);
            }
            Scribe_Values.Look(ref happyAbove, "happyAbove", 0.75f);

            Scribe_Values.Look(ref showWorkTarget, "showWorkTarget", true);
            Scribe_Values.Look(ref workTargetCorner, "workTargetCorner", Corner.TopRight);
            Scribe_Values.Look(ref workTargetSize, "workTargetSize", 0.4f);
            Scribe_Values.Look(ref splitWithTargetPawn, "splitWithTargetPawn", true);
            Scribe_Values.Look(ref darkenInDarkness, "darkenInDarkness", true);
            Scribe_Values.Look(ref darknessStrength, "darknessStrength", 0.6f);

            Scribe_Values.Look(ref weaponShow, "weaponShow", WeaponShow.GameSetting);
            Scribe_Values.Look(ref weaponPlace, "weaponPlace", WeaponPlace.Below);
            Scribe_Values.Look(ref weaponSize, "weaponSize", 0.75f);
            Scribe_Values.Look(ref weaponOpacity, "weaponOpacity", 1f);
            Scribe_Values.Look(ref weaponOffsetX, "weaponOffsetX", 0f);
            Scribe_Values.Look(ref weaponOffsetY, "weaponOffsetY", 0f);
            Scribe_Values.Look(ref weaponBackground, "weaponBackground", IconBackground.None);
            Scribe_Values.Look(ref weaponBackgroundColour, "weaponBackgroundColour", new Color(0.1f, 0.1f, 0.1f, 0.7f));
            Scribe_Values.Look(ref weaponForMechs, "weaponForMechs", true);

            Scribe_Collections.Look(ref markers, "markers", LookMode.Deep);
            Scribe_Collections.Look(ref markerRules, "markerRules", LookMode.Deep);
            Scribe_Values.Look(ref nextMarkerId, "nextMarkerId", 1);
            Scribe_Values.Look(ref markersOnPortraits, "markersOnPortraits", true);
            Scribe_Values.Look(ref portraitMarkerPlace, "portraitMarkerPlace", MarkerPlace.TopLeft);
            Scribe_Values.Look(ref portraitMarkerSize, "portraitMarkerSize", 0.3f);
            Scribe_Values.Look(ref portraitMarkerMax, "portraitMarkerMax", 3);
            Scribe_Values.Look(ref markersOnPawns, "markersOnPawns", true);
            Scribe_Values.Look(ref pawnMarkerSize, "pawnMarkerSize", 0.45f);
            Scribe_Values.Look(ref pawnMarkerHeight, "pawnMarkerHeight", 0.9f);
            Scribe_Values.Look(ref portraitMarkerVertical, "portraitMarkerVertical", false);
            Scribe_Values.Look(ref portraitMarkerOffsetX, "portraitMarkerOffsetX", 0f);
            Scribe_Values.Look(ref portraitMarkerOffsetY, "portraitMarkerOffsetY", 0f);
            Scribe_Values.Look(ref pawnMarkerPlace, "pawnMarkerPlace", PawnMarkerPlace.Above);
            Scribe_Values.Look(ref pawnMarkerVertical, "pawnMarkerVertical", false);
            Scribe_Values.Look(ref markersOnCaravan, "markersOnCaravan", true);
            Scribe_Values.Look(ref caravanSortByMarkers, "caravanSortByMarkers", true);

            Scribe_Values.Look(ref settingsVersion, "settingsVersion", 1);
            if (Scribe.mode == LoadSaveMode.LoadingVars && markers == null)
            {
                ResetMarkers(); // settings saved before markers existed
            }
            if (markerRules == null) markerRules = new List<MarkerRule>();
            if (Scribe.mode == LoadSaveMode.LoadingVars && settingsVersion < 2)
            {
                UpgradeStarterIcons();
                AddBiosculpterMarker();
                settingsVersion = CurrentSettingsVersion;
            }

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (colonistFraming == null) colonistFraming = Framing.DefaultFor(PawnKind.Colonist);
                if (animalFraming == null) animalFraming = Framing.DefaultFor(PawnKind.Animal);
                if (mechFraming == null) mechFraming = Framing.DefaultFor(PawnKind.Mech);
            }
        }
    }
}
