using SPT.Reflection.Patching;
using System.Reflection;
using UnityEngine;
using HarmonyLib;

// SPT 4.0.x (EFT 0.16.8): the FOV clamp class was GClass1053.Class1718 on SPT 3.x - in 0.16.8
// the settings class is GClass1085 and the clamp lives in its nested Class1841.
namespace SamSWAT.FOV
{
    public class SettingsApplierPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GClass1085.Class1841), nameof(GClass1085.Class1841.method_0));
        }

        [PatchPostfix]
        public static void PatchPostfix(int x, ref int __result)
        {
            __result = Mathf.Clamp(x, FovPlugin.MinFov.Value, FovPlugin.MaxFov.Value);
        }
    }
}
