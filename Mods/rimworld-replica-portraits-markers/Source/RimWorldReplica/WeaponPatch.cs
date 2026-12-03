using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Stops the game drawing the weapon under each colonist-bar portrait; PortraitDraw.DrawWeapon
    // draws it instead, with the player's position, size and style.
    [HarmonyPatch(typeof(ColonistBar), nameof(ColonistBar.ColonistBarOnGUI))]
    public static class WeaponPatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo thingIcon = AccessTools.Method(typeof(Widgets), nameof(Widgets.ThingIcon),
                new[] { typeof(Rect), typeof(Thing), typeof(float), typeof(Rot4?), typeof(bool), typeof(float), typeof(bool) });
            MethodInfo skip = AccessTools.Method(typeof(PortraitDraw), nameof(PortraitDraw.SkipGameWeapon));
            bool found = false;
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(thingIcon))
                {
                    ci.operand = skip;
                    found = true;
                }
                yield return ci;
            }
            if (!found)
            {
                Log.Warning("[RimWorld Replica] Couldn't hook the colonist bar weapon icon; the game's own weapon icon will also show.");
            }
        }
    }
}
