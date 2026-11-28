using EFT;
using HarmonyLib;
using System;
using UnityEngine;

namespace Solarint.GrenadeIndicator
{
    // SPT 4.0 conversion: SPT.Reflection.ModulePatch was removed in SPT 4.0.
    // Same target as the original (GameWorldUnityTickListener.Create postfix),
    // now declared directly via a HarmonyPatch attribute and patched by Plugin's PatchAll.
    [HarmonyPatch(typeof(GameWorldUnityTickListener), "Create")]
    internal class AddIndicatorPatch
    {
        [HarmonyPostfix]
        public static void PatchPostfix(GameObject gameObject)
        {
            try {
                gameObject.AddComponent<GrenadeIndicatorComponent>();
            }
            catch (Exception ex) {
                Plugin.Log.LogError(ex);
            }
        }
    }
}