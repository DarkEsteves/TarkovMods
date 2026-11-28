# ConfigurableInventories — Fixes & Changes (JS 3.x → C# 4.0.13)

## Resumo
Conversão completa do mod server-side **ConfigurableInventories** (Harmer) de JavaScript (SPT 3.11+) para C# (SPT 4.0.13). O mod original usava APIs do server 3.x que foram removidas no 4.0 (VFS, etc.). A conversão reescreve toda a lógica em C# nativo com as APIs do SPT 4.0.13.

---

## Lista Detalhada de Fixes

### 1. Conversão de TypeScript/JavaScript → C#

**Problema:** O mod original era escrito em TypeScript/JS (`src/mod.ts`), usando o runtime de mods JS do SPT 3.x. O SPT 4.0 removeu ou alterou significativamente as APIs usadas.

**Fix:** Reescrita completa em C# com as APIs nativas do SPT 4.0.13:
- `DatabaseService` para acesso aos items
- `ModHelper` para paths de config
- `ISptLogger<T>` para logging
- `IOnLoad` interface para lifecycle
- `DatabaseService.GetItems()` em vez de `ItemService` do JS

**Ficheiro:** `ConfigurableInventories.cs` (inteiro)

### 2. Estrutura de classes C#

**Fix:** Criadas as seguintes classes:

```csharp
public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "com.harmer.configurableinventories";
    public override string Name { get; init; } = "Configurable Inventories";
    public override string Author { get; init; } = "Harmer";
    public override SemanticVersioning.Version Version { get; init; } = new("1.6.1");
    public override SemanticVersioning.Range SptVersion { get; init; } = new("~4.0.0");
}

public sealed class InventoryCellConfig
{
    [JsonPropertyName("horizontal")] public int Horizontal { get; init; } = 1;
    [JsonPropertyName("vertical")] public int Vertical { get; init; } = 1;
}

public sealed class InventoryItemConfig
{
    [JsonPropertyName("name")] public string? Name { get; init; }
    [JsonPropertyName("itemID")] public string ItemId { get; init; } = "";
    [JsonPropertyName("layout")] public string Layout { get; init; } = "";
    [JsonPropertyName("removeFilters")] public bool RemoveFilters { get; init; }
    [JsonPropertyName("grid")] public List<InventoryCellConfig> Grid { get; init; } = [];
}

public sealed class EnabledCategoriesConfig
{
    [JsonPropertyName("backpacks")] public bool Backpacks { get; init; } = true;
    [JsonPropertyName("cases")] public bool Cases { get; init; } = true;
    [JsonPropertyName("plateCarriers")] public bool PlateCarriers { get; init; } = true;
    [JsonPropertyName("pockets")] public bool Pockets { get; init; } = true;
    [JsonPropertyName("rigs")] public bool Rigs { get; init; } = true;
    [JsonPropertyName("secureContainers")] public bool SecureContainers { get; init; } = true;
}

[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 10)]
public class ConfigurableInventoriesLoader(
    ISptLogger<ConfigurableInventoriesLoader> logger,
    ModHelper modHelper,
    DatabaseService databaseService) : IOnLoad
```

**Ficheiro:** `ConfigurableInventories.cs` (linhas 16-76)

### 3. Usings necessários

**Fix:** Adicionados: `System`, `System.Linq`, `System.IO`, `System.Threading.Tasks`, `System.Collections.Generic`

### 4. Interface `IOnLoad` com retorno `Task`

**Problema:** O SPT 4.0.13 exige que `OnLoad()` retorne `Task`.

**Fix:** Método assinado como `public Task OnLoad()` com `return Task.CompletedTask;`.

### 5. Lógica de processamento de grids

**Fix:** Método `ProcessItem()` em C# que aplica `GridLayoutName`, `RigLayoutName`, cria grids se não existir, aplica dimensões e remove filters se pedido.

### 6. Deserialização de JSONCs

**Fix:** `JsonSerializerOptions` com `ReadCommentHandling = JsonCommentHandling.Skip`

### 7. Novo ficheiro .csproj (net9.0)

**Fix:** csproj SDK-style com `SPTarkov.Common`, `SPTarkov.DI`, `SPTarkov.Server.Core` 4.0.13

### 8. Config copiada do mod original

## Ficheiros Alterados

| Ficheiro | Alteração |
|----------|-----------|
| `ConfigurableInventories.cs` | Reescrita completa JS → C# |
| `ConfigurableInventories.csproj` | Novo csproj net9.0 |
| `config/` (7 JSONCs) | Copiados do mod original |

## Ficheiros Inalterados

| Ficheiro | Nota |
|----------|------|
| `config/*.jsonc` | Conteúdo original do Harmer mantido |

---

## Build

```
Target: net9.0 (SPT 4.0.13)
Result: Build succeeded — 0 Errors, 6 Warnings (CS8632 nullable, inofensivos)
Output: bin/Release/net9.0/ConfigurableInventories.dll (16.5 KB)
```

## Deploy

Copiar `ConfigurableInventories.dll` + pasta `config` para `J:\Jogos\SPT-4.0.13\SPT\user\mods\ConfigurableInventories\` e reiniciar o server.


**Fix:** Copiados os 7 JSONCs: `backpacks`, `cases`, `inventoriesEnabled`, `plateCarriers`, `pockets`, `rigs`, `secureContainers`

### 9. Pasta renomeada

**Fix:** De `ConfigurableInventories-4.0.13` para `ConfigurableInventories` (nome original)
