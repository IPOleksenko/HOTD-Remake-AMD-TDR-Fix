using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HotdShaderWarmupFix
{
    /// <summary>
    /// Prevents AMD GPU driver timeout (TDR / LiveKernelEvent 141 / DXGI 0x887A0005)
    /// triggered by synchronous ShaderVariantCollection.WarmUp() during scene loads.
    /// Unity compiles needed shader variants lazily on demand into AMD DxCache instead.
    /// </summary>
    [BepInPlugin("fix.hotd.shaderwarmup.tdr", "HOTD Remake AMD TDR Fix", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            var harmony = new Harmony("fix.hotd.shaderwarmup.tdr");
            harmony.PatchAll(typeof(Hooks));
            Log.LogInfo("Loaded HOTD Remake AMD TDR Fix (skipping synchronous shader warmup).");
        }

        private static class Hooks
        {
            [HarmonyPatch(typeof(ShaderVariantCollection), "WarmUp")]
            [HarmonyPrefix]
            private static bool SkipCollectionWarmUp(ShaderVariantCollection __instance)
            {
                string name = __instance != null ? __instance.name : "<null>";
                int count = __instance != null ? __instance.shaderCount : 0;
                Log.LogInfo("Skipped synchronous ShaderVariantCollection.WarmUp(" + name + ", shaders=" + count + ").");
                return false;
            }

            [HarmonyPatch(typeof(Shader), "WarmupAllShaders")]
            [HarmonyPrefix]
            private static bool SkipWarmupAllShaders()
            {
                Log.LogInfo("Skipped synchronous Shader.WarmupAllShaders().");
                return false;
            }
        }
    }
}
