using SPT.Reflection.Patching;
using EFT.UI;
using EFT.UI.Settings;
using System.Reflection;
using HarmonyLib;

// SPT 4.0.x (EFT 0.16.8): the game settings class was GClass1053 on SPT 3.x - it is GClass1085 now,
// and GameSettingsTab.Show receives it as a method parameter (gameSettings) instead of a field.
using GameSettingsClass = GClass1085;

namespace SamSWAT.FOV
{
    public class FovPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameSettingsTab), nameof(GameSettingsTab.Show));
        }

        [PatchPostfix]
        private static void PatchPostfix(NumberSlider ____fov, GameSettingsClass gameSettings)
        {
            if (FovPlugin.MaxFov.Value < FovPlugin.MinFov.Value)
            {
                FovPlugin.MinFov.Value = 50;
                FovPlugin.MaxFov.Value = 75;
            }

            SettingsTab.BindNumberSliderToSetting(____fov, gameSettings.FieldOfView, FovPlugin.MinFov.Value, FovPlugin.MaxFov.Value);
        }
    }
}
