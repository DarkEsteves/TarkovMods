# Grenade Indicator — Fixes & Changes (SPT 3.x → 4.0.13)

## Resumo
Conversão do mod client-side **Grenade Indicator** (Solarint) de SPT 3.x para SPT 4.0.13. O mod original usava `SPT.Reflection.Patching.ModulePatch`, que foi **removido no SPT 4.0**. A conversão substitui o sistema de patching por Harmony direto.

---

## Lista Detalhada de Fixes

### 1. Remoção do `SPT.Reflection.ModulePatch` (AddIndicatorPatch.cs)

**Problema:** O SPT 4.0 removeu o namespace `SPT.Reflection.Patching` e a classe `ModulePatch`. O código original herdava de `ModulePatch`, usava `GetTargetMethod()` para definir o alvo e chamava `Enable()` para aplicar o patch.

**Fix:**
- Removida a herança de `ModulePatch`
- Removidos `GetTargetMethod()` e `Enable()`
- Adicionado atributo `[HarmonyPatch(typeof(GameWorldUnityTickListener), "Create")]` diretamente na classe
- Adicionado atributo `[HarmonyPostfix]` ao método `PatchPostfix`
- O patch é agora aplicado via `Harmony.PatchAll()` no `Plugin.Awake()`

**Ficheiro:** `AddIndicatorPatch.cs`

### 2. Conversão do sistema de patching no Plugin.cs

**Problema:** O `Plugin.Awake()` original instanciava `new AddIndicatorPatch().Enable()` usando a API removida.

**Fix:**
- Adicionada campo `private Harmony _harmony;`
- `Awake()`: substituído por:
  ```csharp
  _harmony = new Harmony("solarint.grenadeIndicator");
  _harmony.PatchAll(Assembly.GetExecutingAssembly());
  ```
- Adicionado `OnDestroy()` com `_harmony?.UnpatchSelf()` para limpeza correta ao descarregar o mod
- Adicionados usings: `HarmonyLib`, `System.Reflection`

**Ficheiro:** `Plugin.cs` (linhas 18-33)

### 3. Logger atualizado

**Problema:** O código original usava `Logger.LogError` diretamente do `ModulePatch`.

**Fix:** Todas as chamadas de log agora usam `Plugin.Log.LogError(ex)` (logger estático do plugin), mantendo consistência com o padrão BepInEx.

**Ficheiro:** `AddIndicatorPatch.cs` (linha 21)

### 4. Novo ficheiro .csproj (net472)

**Problema:** O mod original usava um csproj legado (Formato antigo/non-SDK style) com referências a `spt-reflection` e outras libs do SPT 3.x.

**Fix:** Criado novo csproj SDK-style:
- `TargetFramework`: `net472` (.NET Framework 4.7.2 — requisito do SPT 4.0.13)
- `GenerateAssemblyInfo`: `false` (evita conflito com `AssemblyInfo.cs`)
- `AssemblyName`: `Solarint-GrenadeIndicator`
- Referências diretas às DLLs do jogo em `J:\Jogos\SPT-4.0.13\`:
  - `BepInEx`, `0Harmony` (de `BepInEx/core/`)
  - `Assembly-CSharp`, `Comfort`, `Unity.Postprocessing.Runtime`, `UnityEngine`, `UnityEngine.CoreModule`, `UnityEngine.IMGUIModule`, `UnityEngine.PhysicsModule`, `UnityEngine.TextRenderingModule` (de `EscapeFromTarkov_Data/Managed/`)
- `Microsoft.NETFramework.ReferenceAssemblies` adicionado para restore correto
- **Sem post-build copy** — a DLL não é copiada automaticamente para o jogo (o Bruno copia à mão)

**Ficheiro:** `GrenadeIndicator-4.0.13.csproj`

### 5. Validação de APIs EFT/Unity

**Verificação:** Confirmado que todas as APIs usadas pelo mod continuam válidas no SPT 4.0.13:
- `GameWorldUnityTickListener.Create` — existe
- `BotEventHandler.OnGrenadeThrow` — existe
- `Grenade.Id`, `Throwable.DestroyEvent` — existem
- `CameraClass.SSAA` — existe
- `Singleton<T>.Instance` — existe
- `GameWorld.OnDispose` — existe

Nenhuma alteração necessária — o código EFT/Unity puro manteve-se intacto.

### 6. Configuração F12 preservada

**Verificação:** Todas as 13 opções do ConfigurationManager foram preservadas intactas:
- `Mod Enabled`, `Require LOS`, `Indicator Size`, `Draw Trail`, `Draw Shadows on Trail`
- `Trail Start Size`, `Trail End Size`, `Trail Expire Time`
- `Indicator Color Mode`, `Trail Color Mode`, `Custom R/G/B`

Nenhuma alteração — são puro BepInEx `Config.Bind()`.

---

## Ficheiros Alterados

| Ficheiro | Alteração |
|----------|-----------|
| `AddIndicatorPatch.cs` | Conversão ModulePatch → Harmony direto |
| `Plugin.cs` | Awake/OnDestroy com Harmony; usings |
| `GrenadeIndicator-4.0.13.csproj` | Novo csproj SDK-style net472 |

## Ficheiros Inalterados

| Ficheiro | Nota |
|----------|------|
| `Plugin.cs` (restante) | Settings, GrenadeIndicatorComponent, TrackedGrenade — EFT/Unity puro |
| `TrackedGrenade.cs` | Lógica de tracking — inalterada |
| `GrenadeIndicatorComponent.cs` | Componente MonoBehaviour — inalterada |
| `DebugGizmos.cs` | Gizmos de debug — inalterada |
| `GUIObject.cs` | Objetos GUI — inalterada |
| `StyleState.cs` | Estados de estilo — inalterada |
| `ApplyToStyle.cs` | Aplicação de estilos — inalterada |
| `ConfigurationManager.cs` | Config F12 — inalterada |
| `Properties/AssemblyInfo.cs` | Metadados — inalterada |

---

## Build

```
Target: net472
Result: Build succeeded — 0 Warnings, 0 Errors
Output: bin/Release/net472/Solarint-GrenadeIndicator.dll
```

## Nota Importante

A DLL **não é copiada automaticamente** para o jogo. Após compilar, copiar manualmente:
```
bin/Release/net472/Solarint-GrenadeIndicator.dll → J:\Jogos\SPT-4.0.13\BepInEx\plugins\
```
