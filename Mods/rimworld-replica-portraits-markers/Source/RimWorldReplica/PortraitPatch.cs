using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldReplica
{
    // Hooks into the game's colonist-bar portrait drawing. Each drawing step of interest is
    // routed through a method in PortraitDraw, which applies the settings and then draws.
    [HarmonyPatch(typeof(ColonistBarColonistDrawer), nameof(ColonistBarColonistDrawer.DrawColonist))]
    public static class PortraitPatch
    {
        public static void Prefix(Rect rect, Pawn colonist)
        {
            PortraitDraw.Begin(colonist, rect);
        }

        public static void Postfix(Rect rect, Pawn colonist)
        {
            try
            {
                PortraitDraw.DrawOverlays(rect, colonist);
            }
            finally
            {
                PortraitDraw.End();
            }
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            Type drawer = typeof(ColonistBarColonistDrawer);

            MethodInfo guiDrawTexture = AccessTools.Method(typeof(GUI), nameof(GUI.DrawTexture), new[] { typeof(Rect), typeof(Texture) });
            MethodInfo drawAtlas = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawAtlas), new[] { typeof(Rect), typeof(Texture2D) });
            MethodInfo drawBoxSolid = AccessTools.Method(typeof(Widgets), nameof(Widgets.DrawBoxSolid), new[] { typeof(Rect), typeof(Color) });
            MethodInfo portraitGet = AccessTools.Method(typeof(PortraitsCache), nameof(PortraitsCache.Get));
            MethodInfo drawIcons = AccessTools.Method(drawer, "DrawIcons");
            MethodInfo drawLabel = AccessTools.Method(typeof(GenMapUI), nameof(GenMapUI.DrawPawnLabel),
                new[] { typeof(Pawn), typeof(Vector2), typeof(float), typeof(float), typeof(Dictionary<string, string>), typeof(GameFont), typeof(bool), typeof(bool) });

            // "After loading this texture field, the next call to X becomes our method."
            ReplaceAfterField(code, AccessTools.Field(typeof(ColonistBar), nameof(ColonistBar.BGTex)), guiDrawTexture, nameof(PortraitDraw.DrawBackground));
            ReplaceAfterField(code, AccessTools.Field(drawer, "MoodAtlas"), drawAtlas, nameof(PortraitDraw.DrawMoodAtlas));
            ReplaceAfterField(code, AccessTools.Field(drawer, "MoodBGTex"), guiDrawTexture, nameof(PortraitDraw.DrawMoodFill));
            ReplaceAfterField(code, AccessTools.Field(drawer, "MoodGradient"), guiDrawTexture, nameof(PortraitDraw.DrawMoodGradient));

            // Portrait: swap the texture lookup, and the draw call right after it.
            int getIndex = code.FindIndex(c => c.Calls(portraitGet));
            if (getIndex >= 0)
            {
                code[getIndex].operand = AccessTools.Method(typeof(PortraitDraw), nameof(PortraitDraw.GetPortrait));
                int drawIndex = code.FindIndex(getIndex, c => c.Calls(guiDrawTexture));
                Replace(code, drawIndex, nameof(PortraitDraw.DrawPortrait));
            }
            else
            {
                Warn("PortraitsCache.Get");
            }

            Replace(code, code.FindIndex(c => c.Calls(drawBoxSolid)), nameof(PortraitDraw.DrawMoodTint));
            Replace(code, code.FindIndex(c => c.Calls(drawIcons)), nameof(PortraitDraw.DrawIcons));
            Replace(code, code.FindIndex(c => c.Calls(drawLabel)), nameof(PortraitDraw.DrawLabel));
            return code;
        }

        private static void ReplaceAfterField(List<CodeInstruction> code, FieldInfo field, MethodInfo call, string replacement)
        {
            int fieldIndex = code.FindIndex(c => c.LoadsField(field));
            if (fieldIndex < 0)
            {
                Warn(field.Name);
                return;
            }
            Replace(code, code.FindIndex(fieldIndex, c => c.Calls(call)), replacement);
        }

        private static void Replace(List<CodeInstruction> code, int index, string replacement)
        {
            if (index < 0)
            {
                Warn(replacement);
                return;
            }
            code[index].opcode = OpCodes.Call;
            code[index].operand = AccessTools.Method(typeof(PortraitDraw), replacement);
        }

        private static void Warn(string what)
        {
            Log.Warning("[RimWorld Replica] Couldn't hook portrait step '" + what + "'. That option won't work; another mod or a game update may have changed it.");
        }
    }
}
