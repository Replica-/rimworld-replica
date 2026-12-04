using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    public class RimWorldReplicaMod : Mod
    {
        public static ReplicaSettings Settings;
        public static RimWorldReplicaMod Instance;

        public RimWorldReplicaMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<ReplicaSettings>();
            new Harmony("replica.rimworldreplica").PatchAll(typeof(RimWorldReplicaMod).Assembly);
            Log.Message("[RimWorld Replica] Loaded!");
        }

        public override string SettingsCategory() => "RimWorld Replica Portraits & Markers";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            bool below = Settings.showBelow, mechs = Settings.showMechs, animals = Settings.showAnimals, named = Settings.onlyNamedAnimals;
            int cols = Settings.belowColumns, rows = Settings.belowRows;
            float size = Settings.portraitSize;
            int ccols = Settings.colonistColumns, crows = Settings.colonistRows;

            SettingsUI.Draw(inRect);

            // Rebuild the bar straight away when who/where changes, so the preview and bar stay in step.
            if (below != Settings.showBelow || mechs != Settings.showMechs || animals != Settings.showAnimals
                || named != Settings.onlyNamedAnimals || cols != Settings.belowColumns || rows != Settings.belowRows
                || size != Settings.portraitSize || ccols != Settings.colonistColumns || crows != Settings.colonistRows)
            {
                ColonistBarPatch.RefreshBar();
            }
        }

        public override void WriteSettings()
        {
            base.WriteSettings();
            ColonistBarPatch.RefreshBar();
        }
    }
}
