# Grenade Indicator — SPT 4.0.13

Conversão do mod **Grenade Indicator** (Solarint) para SPT 4.0.13.

## O que foi mudado

- **Sistema de patching:** `SPT.Reflection.ModulePatch` (removido no SPT 4.0) → `HarmonyPatch` direto
- **Plugin.cs:** `Awake()` usa agora `Harmony.PatchAll()`; adicionado `OnDestroy()` com `UnpatchSelf()`
- **.csproj:** Novo projeto SDK-style (`net472`) com referências diretas às DLLs do jogo
- **Logger:** Atualizado para `Plugin.Log` (padrão BepInEx)

## O que ficou igual

- Toda a lógica EFT/Unity (tracking de granadas, componentes, GUI, gizmos)
- Todas as **13 opções do menu F12** (ConfigurationManager)
- `TrackedGrenade`, `GrenadeIndicatorComponent`, `DebugGizmos`, `GUIObject`, `StyleState`, `ApplyToStyle`

## Instalar

1. Compilar: `dotnet build -c Release`
2. Copiar `bin/Release/net472/Solarint-GrenadeIndicator.dll` para `J:\Jogos\SPT-4.0.13\BepInEx\plugins\`
3. Reiniciar o jogo

## Build

```
net472 | 0 Warnings | 0 Errors
```
