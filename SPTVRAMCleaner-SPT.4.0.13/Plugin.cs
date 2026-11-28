using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using System;
using SPTVRAMCleaner.Patches;
using UnityEngine;

namespace SPTVRAMCleaner
{
    [BepInPlugin("com.matsix.sptvramcleaner", "SPTVRAMCleaner-matsix", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource MyLog;
        public static bool cleanerRan = false;

        private static ConfigEntry<bool> _cfgEnabled;
        private static ConfigEntry<bool> _cfgCleanOnStart;
        private static ConfigEntry<bool> _cfgCleanOnExit;
        private static ConfigEntry<bool> _cfgPeriodicEnabled;
        private static ConfigEntry<float> _cfgPeriodicMinutes;
        private static ConfigEntry<KeyboardShortcut> _cfgManualHotkey;
        private static ConfigEntry<bool> _cfgVerbose;

        private static bool _raidActive = false;
        private static float _lastCleanup = -9999f;

        private void Awake()
        {
            MyLog = Logger;

            _cfgEnabled = Config.Bind("1. Geral", "Enabled", true,
                "Liga/desliga todo o mod (limpezas automaticas e manual).");
            _cfgCleanOnStart = Config.Bind("1. Geral", "Clean on raid start", true,
                "Limpar VRAM/RAM no inicio de cada raid.");
            _cfgCleanOnExit = Config.Bind("1. Geral", "Clean on raid exit", true,
                "Limpar VRAM/RAM ao sair da raid (quando o mundo da raid e destruido).");
            _cfgPeriodicEnabled = Config.Bind("2. Limpeza periodica", "Enabled", true,
                "Limpar tambem periodicamente durante a raid (janela de tempo configuravel abaixo).");
            _cfgPeriodicMinutes = Config.Bind("2. Limpeza periodica", "Interval minutes", 10f,
                new ConfigDescription("Minutos entre limpezas durante a raid.",
                    new AcceptableValueRange<float>(1f, 120f)));
            _cfgManualHotkey = Config.Bind("3. Limpeza manual", "Hotkey", new KeyboardShortcut(KeyCode.Keypad0),
                "Tecla para forcar uma limpeza manual (funciona dentro e fora da raid).");
            _cfgVerbose = Config.Bind("4. Avancado", "Verbose diagnostics", true,
                "Registar no log cada evento disparado (inicio/saida de raid, caminhos usados).");

            Logger.LogInfo("VRAMCleaner 1.1.0 loaded (fluxo SPT 4.0.13 + config F12)");

            new VRAMCleanerRaidStart().Enable();
            new VRAMCleanerPveLoading().Enable();
            new VRAMCleanerResetOldShow().Enable();
            new VRAMCleanerResetScreenShow().Enable();
            new VRAMCleanerRaidExit().Enable();
        }

        /// <summary>
        /// Chamado pelos patches de inicio de raid (qualquer fluxo).
        /// </summary>
        public static void OnRaidStart(string source)
        {
            LogVerbose($"Diagnostico: {source} FOI chamado (inicio de raid)");
            cleanerRan = false;
            _raidActive = true;
            if (_cfgCleanOnStart.Value)
                RunCleanup(source);
        }

        /// <summary>
        /// Chamado quando o mundo da raid e destruido (saida da raid).
        /// </summary>
        public static void OnRaidExit()
        {
            if (!_raidActive) return;
            _raidActive = false;
            LogVerbose("Diagnostico: GameWorld.Dispose FOI chamado (fim da raid)");
            if (_cfgCleanOnExit.Value)
                RunCleanup("Saida da raid", force: true);
        }

        /// <summary>
        /// Executa o cleanup. force=true ignora o flag de "ja correu nesta raid".
        /// </summary>
        public static void RunCleanup(string source, bool force = false)
        {
            if (!_cfgEnabled.Value) return;

            if (!force && cleanerRan)
            {
                LogVerbose($"Cleanup ignorado via {source} (ja executado nesta raid)");
                return;
            }

            cleanerRan = true;
            _lastCleanup = Time.realtimeSinceStartup;
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Resources.UnloadUnusedAssets();
                MyLog.LogInfo($"[SPTVRAMCleaner] Unused Assets have been unloaded - VRAM cleaned via {source}");
            }
            catch (Exception ex)
            {
                MyLog.LogError($"[SPTVRAMCleaner] Cleanup falhou via {source}: {ex}");
            }
        }

        public static void LogVerbose(string msg)
        {
            if (_cfgVerbose != null && _cfgVerbose.Value)
                MyLog.LogInfo("[SPTVRAMCleaner] " + msg);
        }

        private void Update()
        {
            if (!_cfgEnabled.Value) return;

            // Hotkey de limpeza manual
            var hk = _cfgManualHotkey.Value;
            if (hk.MainKey != KeyCode.None && hk.IsDown())
            {
                MyLog.LogInfo("[SPTVRAMCleaner] Limpeza manual acionada por hotkey");
                RunCleanup("Manual (hotkey)", force: true);
                return;
            }

            // Limpeza periodica durante a raid (janela de tempo configuravel)
            if (_raidActive && _cfgPeriodicEnabled.Value)
            {
                float interval = _cfgPeriodicMinutes.Value * 60f;
                if (interval > 0f && Time.realtimeSinceStartup - _lastCleanup >= interval)
                {
                    RunCleanup($"Intervalo periodico ({_cfgPeriodicMinutes.Value:0} min)");
                }
            }
        }
    }
}


