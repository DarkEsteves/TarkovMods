using EFT;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;
using System;
using System.Reflection;

namespace SPTVRAMCleaner.Patches
{
    /// <summary>
    /// Caminho classico: PreloaderUI.ShowRaidStartInfo (usado ate ~0.15 / raids online).
    /// No EFT 0.16.9 a assinatura mudou para (Int64, DateTime, GameDateTime, EPlayerSide, String, String).
    /// </summary>
    internal class VRAMCleanerRaidStart : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PreloaderUI), nameof(PreloaderUI.ShowRaidStartInfo));
        }

        [PatchPostfix]
        static void Postfix()
        {
            Plugin.OnRaidStart("ShowRaidStartInfo (classico)");
        }
    }

    /// <summary>
    /// Caminho novo do 0.16.9: ShowPveLoadingScreen - fluxo de loading PVE/offline
    /// usado pelo SPT 4.0.13, que substitui o ecra de inicio de raid classico.
    /// </summary>
    internal class VRAMCleanerPveLoading : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PreloaderUI), nameof(PreloaderUI.ShowPveLoadingScreen));
        }

        [PatchPostfix]
        static void Postfix()
        {
            Plugin.OnRaidStart("ShowPveLoadingScreen (PVE)");
        }
    }

    /// <summary>
    /// Reset do flag: overload antigo Show(Profile, DateTime).
    /// </summary>
    internal class VRAMCleanerResetOldShow : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.UI.Matchmaker.MatchmakerFinalCountdown), "Show",
                new[] { typeof(Profile), typeof(DateTime) });
        }

        [PatchPrefix]
        static void Prefix()
        {
            Plugin.LogVerbose("Diagnostico: MatchmakerFinalCountdown.Show(Profile, DateTime) FOI chamado (reset)");
            Plugin.cleanerRan = false;
        }
    }

    /// <summary>
    /// Reset do flag: overload novo virtual Show(FinalCountdownScreenClass),
    /// chamado via ShowScreen no 0.16.9 (fluxo LocalGame e Fika).
    /// </summary>
    internal class VRAMCleanerResetScreenShow : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            var countdownType = AccessTools.TypeByName("EFT.UI.Matchmaker.MatchmakerFinalCountdown");
            if (countdownType == null) return null;

            MethodBase target = null;
            foreach (var m in AccessTools.GetDeclaredMethods(countdownType))
            {
                if (m.Name != "Show") continue;
                var ps = m.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType.Name == "FinalCountdownScreenClass")
                {
                    target = m;
                    break;
                }
            }
            return target;
        }

        [PatchPrefix]
        static void Prefix()
        {
            Plugin.LogVerbose("Diagnostico: MatchmakerFinalCountdown.Show(FinalCountdownScreenClass) FOI chamado (reset)");
            Plugin.cleanerRan = false;
        }
    }

    /// <summary>
    /// Saida da raid: GameWorld.Dispose e chamado quando o mundo da raid e destruido
    /// (extract, morte, retorno ao menu). Outros mods ja o patcham nesta instalacao.
    /// </summary>
    internal class VRAMCleanerRaidExit : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            var m = AccessTools.Method(typeof(GameWorld), "Dispose");
            if (m != null) return m;

            // Fallback: procura Dispose sem parametros nos metodos declarados
            foreach (var mm in AccessTools.GetDeclaredMethods(typeof(GameWorld)))
            {
                if (mm.Name == "Dispose" && mm.GetParameters().Length == 0)
                    return mm;
            }
            return null;
        }

        [PatchPostfix]
        static void Postfix()
        {
            Plugin.OnRaidExit();
        }
    }
}


