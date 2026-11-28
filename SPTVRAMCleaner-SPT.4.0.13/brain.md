# SPTVRAMCleaner — Brain

> Este ficheiro documenta a lógica, decisões e estrutura do mod **SPTVRAMCleaner** para SPT 4.0.13. Serve como referência para manutenção, debug e expansão futura.

---

## 📌 O que é

**SPTVRAMCleaner** é um plugin BepInEx para SPTarkov que limpa VRAM/RAM automaticamente:
- **No início de cada raid** (compatível com o fluxo novo do EFT 0.16.9: `ShowPveLoadingScreen` **ou** clássico `ShowRaidStartInfo`)
- **Ao sair da raid** (`GameWorld.Dispose`)
- **Periodicamente durante a raid** (janela de tempo configurável)
- **Manualmente por hotkey**

Tudo configurável no menu **F12** (BepInEx Configuration Manager) ou em `BepInEx/config/com.matsix.sptvramcleaner.cfg`.

---

## 🏗️ Estrutura do Projeto

```
SPTVRAMCleaner/
├── Plugin.cs                          ← Entry point BepInEx
├── Patches/
│   └── VRAMCleaner.cs                 ← Patches Harmony (2 classes)
├── SPTVRAMCleaner.csproj              ← Projeto original
├── SPTVRAMCleaner.BuildCheck.csproj   ← Build temporário (não commitar)
├── Properties/
│   └── AssemblyInfo.cs                ← Metadados do assembly
└── README.md                          ← Documentação do autor
```

---

## 🔧 Como Funciona

### Fluxo de Execução

1. **Plugin.Awake()** → Regista 2 patches Harmony:
   - `VRAMCleaner` (Postfix em `PreloaderUI.ShowRaidStartInfo`)
   - `VRAMCleanerReset` (Prefix em `MatchmakerFinalCountdown.Show`)

2. **Quando o jogador entra na raid:**
   - `ShowRaidStartInfo` é chamado (countdown terminou, raid vai começar)
   - O `VRAMCleaner.Postfix` executa **uma vez por raid**:
     ```csharp
     if (cleanerRan == false) {
         cleanerRan = true;
         GC.Collect();
         GC.WaitForPendingFinalizers();
         Resources.UnloadUnusedAssets();
     }
     ```

3. **Quando começa uma nova raid (matchmaking):**
   - `MatchmakerFinalCountdown.Show` é chamado
   - O `VRAMCleanerReset.Prefix` reset `cleanerRan = false`

### Porquê esta abordagem?

- **Uma vez por raid** — Evita lag spikes constantes. O cleanup causa um pequeno stutter (~100-200ms).
- **Postfix em ShowRaidStartInfo** — Executa no frame exato em que o jogo transita do lobby para a raid, antes de carregar os assets do mapa.
- **Flag `cleanerRan`** — Previne múltiplas execuções se `ShowRaidStartInfo` for chamado mais de uma vez (ex.: reconnection).

---

## 📐 Decisões Técnicas

### Alvos dos Patches (v1.1.0)

| Patch | Alvo | Tipo | Quando executa |
|-------|-------|------|----------------|
| `VRAMCleanerRaidStart` | `PreloaderUI.ShowRaidStartInfo` (classico) | Postfix | Loading classico de raid (assinatura nova no 0.16.9: 6 params) |
| `VRAMCleanerPveLoading` | `PreloaderUI.ShowPveLoadingScreen` | Postfix | Loading PVE — fluxo usado pelo SPT 4.0.13 |
| `VRAMCleanerResetOldShow` | `MatchmakerFinalCountdown.Show(Profile, DateTime)` | Prefix | Countdown (overload antigo) — reset do flag |
| `VRAMCleanerResetScreenShow` | `MatchmakerFinalCountdown.Show(FinalCountdownScreenClass)` (virtual) | Prefix | Countdown (overload novo via ShowScreen) — reset do flag |
| `VRAMCleanerRaidExit` | `GameWorld.Dispose` | Postfix | Saida da raid (extract/morte/menu) |

**Importante (SPT 4.0.13 / EFT 0.16.9.40087):** o fluxo de loading offline passou ao `ShowPveLoadingScreen`; o `ShowRaidStartInfo` classico mantem-se como fallback. O cleanup corre uma vez por raid no primeiro caminho que disparar (`RunCleanup`), salvo `force=true` (saida/manual).

### Configuração (menu F12 — BepInEx Configuration Manager)

| Secção | Opção | Default | Descrição |
|---|---|---|---|
| 1. Geral | Enabled | true | Liga/desliga tudo |
| 1. Geral | Clean on raid start | true | Limpeza no início da raid |
| 1. Geral | Clean on raid exit | true | Limpeza ao sair da raid |
| 2. Limpeza periodica | Enabled | true | Limpeza periódica durante a raid |
| 2. Limpeza periodica | Interval minutes | 10 | Janela de tempo entre limpezas (1-120) |
| 3. Limpeza manual | Hotkey | Keypad0 | Força limpeza manual (dentro/fora de raid) |
| 4. Avancado | Verbose diagnostics | true | Log detalhado de cada evento |

### Dependências

| DLL | Origem |
|-----|--------|
| `0Harmony.dll` | `BepInEx/core/` |
| `BepInEx.dll` | `BepInEx/core/` |
| `spt-reflection.dll` | `BepInEx/plugins/spt/` |
| `Assembly-CSharp.dll` | `EscapeFromTarkov_Data/Managed/` |
| `UnityEngine.dll` | `EscapeFromTarkov_Data/Managed/` |
| `UnityEngine.CoreModule.dll` | `EscapeFromTarkov_Data/Managed/` |

### Target Framework

- **netstandard2.1** — Compatível com SPT 4.0.x (BepInEx 5.x)
- **Não usar JetBrains.Annotations** — Evita dependência extra

---

## 🐛 Debug

### Logs

O mod loga via `ManualLogSource` do BepInEx:

```
[Info : SPTVRAMCleaner] VRAMCleaner loaded!
[Info : SPTVRAMCleaner] Unused Assets have been unloaded - VRAM Usage cleaned
[Info : SPTVRAMCleaner] VRAMCleanerReset - Resetting cleanerRan to false
```

Ver em: `BepInEx/LogOutput.log`

### Problemas Conhecidos

1. **Lag spike inicial** — ~100-200ms stutter quando executa. É expectável.
2. **Não limpa durante a raid** — Se o jogador ficar muito tempo num mapa, VRAM acumula. Ver "Melhorias Futuras".

---

## 🔮 Melhorias Futuras (TODO)

- [x] Config BepInEx para ligar/desligar o cleanup (v1.1.0 — menu F12)
- [x] Intervalo configurável (v1.1.0 — limpeza periódica durante a raid)
- [x] Mostrar nos logs qual caminho de loading disparou (v1.1.0 — verbose diagnostics)
- [x] Opção para limpar ao sair da raid (v1.1.0 — GameWorld.Dispose)
- [x] Hotkey para cleanup manual (v1.1.0 — Keypad0, configurável no F12)
- [ ] Medir VRAM antes/depois e registar nos logs

---

## 📝 Notas de Build

Para compilar contra SPT 4.0.13:

```bash
cd SPTVRAMCleaner
# Copiar Refs do SPT 4.0.13 para pasta Refs/
dotnet build SPTVRAMCleaner.BuildCheck.csproj -c Release
# Output: bin/Release/netstandard2.1/SPTVRAMCleaner.dll
```

Copiar `SPTVRAMCleaner.dll` para `BepInEx/plugins/`.

---

_Última actualização: 2026-09-05 (v1.1.0 — fix fluxo 0.16.9 + config F12 + saida de raid + hotkey + intervalo)_
