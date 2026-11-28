# CNN-Containers — Fixes & Changes (Barter via Config)

## Resumo
Adição de suporte a **barter configurável** ao mod server-side **CNN-Containers** (Cannuccia) na tag `v4.4.0` (target SPT 4.0.13). O mod original só vendia containers por dinheiro. Esta versão permite definir itens de barter via JSON na config, ativando trocas por itens em vez de moeda.

---

## Lista Detalhada de Fixes

### 1. Novo campo `barterItems` na `ContainerConfig` (CnnContainers.cs)

**Problema:** O mod original apenas suportava venda por moeda (`price`). Não havia mecanismo para vender containers em troca de itens.

**Fix:** Adicionada propriedade opcional à record `ContainerConfig`:
```csharp
[JsonPropertyName("barterItems")] public BarterItemConfig[]? BarterItems { get; init; }
```

**Ficheiro:** `CnnContainers.cs` (linha 41)

### 2. Nova record `BarterItemConfig` (CnnContainers.cs)

**Problema:** Não existia tipo para representar itens de barter na config.

**Fix:** Criada record:
```csharp
public record BarterItemConfig
{
    [JsonPropertyName("tpl")]   public string Tpl { get; init; } = "";
    [JsonPropertyName("count")] public int Count { get; init; } = 1;
}
```

**Ficheiro:** `CnnContainers.cs` (linhas 50-54)

### 3. Lógica de construção do `BarterScheme` (CnnContainers.cs)

**Problema:** O método `AddToTraderAssorts()` construía sempre o `BarterScheme` com moeda.

**Fix:** Adicionada verificação condicional:

```csharp
if (cc is not null && cc.BarterItems is { Length: > 0 })
{
    var barterEntry = new List<BarterScheme>();
    foreach (var barterItem in cc.BarterItems)
    {
        barterEntry.Add(new BarterScheme
        {
            Template = new MongoId(barterItem.Tpl),
            Count = barterItem.Count
        });
    }
    assort.BarterScheme[assortItemId] = new List<List<BarterScheme>> { barterEntry };
}
else
{
    assort.BarterScheme[assortItemId] = new List<List<BarterScheme>>
    {
        new List<BarterScheme>
        {
            new BarterScheme { Template = new MongoId(currencyId), Count = cfgPrice }
        }
    };
}
```

**Comportamento:**
- `barterItems` definido e não vazio → ignora `price`, constrói barter com os itens
- `barterItems` ausente/vazio → comportamento original (moeda)
- Todos os itens no array são exigidos **juntos** numa única troca (AND lógico)
- `Template` aceita **qualquer `_tpl` de item** (não só moedas)

**Ficheiro:** `CnnContainers.cs` (linhas 759-785)


## Ficheiros Alterados

| Ficheiro | Alteração |
|----------|-----------|
| `CnnContainers.cs` | +`BarterItemConfig` record; +`barterItems` em `ContainerConfig`; lógica de barter em `AddToTraderAssorts()` |
| `config/config.jsonc` | Documentação + exemplo comentado |

## Ficheiros Inalterados

| Ficheiro | Nota |
|----------|------|
| `CnnContainers.cs` (restante) | Toda a lógica original de grids, filtros, traders |
| `CNN-Containers.csproj` | Projeto inalterado |
| `config/config.jsonc` (restante) | Preços e definições dos containers intactos |

---

## Containers Suportados

O barter pode ser aplicado a qualquer um dos 7 containers com trader:

| Container | Trader | Moeda original |
|-----------|--------|----------------|
| Gear Box | Ragman | Rúbulos |
| Mod Case | Peacekeeper | Dólares |
| Ammo Bag | Prapor | Rúbulos |
| Recycled FAK | Therapist | Rúbulos |
| Small Fridge | Jaeger | Rúbulos |
| Small Toolbox | Skier | Euros |
| Wooden Box | Jaeger | Rúbulos |

**Nota:** O Mapbook e o Onyx mantêm o comportamento próprio (o Onyx já era barter no código original).

---

## Build

```
Target: net9.0 (SPT 4.0.13)
Result: Build succeeded — 0 Warnings, 0 Errors
Output: bin/Release/CNN-Containers/CNN-Containers.dll
       bin/Release/CNN-Containers-v4.4.0.zip (dll + bundles + config)
```

## Deploy

1. Backup: DLL + config atuais → `D:\Projectos\Temp\CNN-Containers-backup-20260831\`
2. Copiar `CNN-Containers.dll` para `J:\Jogos\SPT-4.0.13\SPT\user\mods\CNN-Containers\`
3. Config já instalada mantém preços intactos (gearBox 1M, modCase 2000, ammoBag 200k, R-FAK 300k, fridge 238k, toolbox 1500, woodenBox 1.2M, mapbook 165k)
4. Reiniciar server SPT

## Reversibilidade

- **Reverter ao dinheiro:** apagar a linha `barterItems` da config (o `price` volta a valer)
- **Restaurar DLL antiga:** copiar do backup

### 4. Documentação na config (config.jsonc)

**Fix:** Adicionada secção de documentação no topo:

```jsonc
// barterItems           - OPTIONAL: turns the trader sale into a BARTER instead of money.
//                         Array of items required TOGETHER: {"tpl": "<item _id>", "count": <n>}.
//                         When barterItems is set, "price" is ignored.
//                         Example (Mod Case for 3x Graphic Card + 2x Wire):
//                           "barterItems": [{ "tpl": "57347ca9245977452a", "count": 3 }, { "tpl": "57347b772459773745045055", "count": 2 }]
//                         Common barter items:
//                           Graphic Card "57347ca9245977452a" - Wire "57347b772459773745045055"
//                           Car Battery "573478bc24597738002c6175" - Powercord "5734795124597737a23b326c"
//                           CPU Fan "573477e124597737dd42e9b1" - CPU "573476f724597737e04d1545"
```

**Ficheiro:** `config/config.jsonc` (linhas 22-30)

### 5. Exemplo comentado no Mod Case (config.jsonc)

**Fix:** Adicionado exemplo comentado:
```jsonc
// "barterItems": [{ "tpl": "57347ca9245977452a", "count": 3 }],  // 3x Graphic Card
```

**Ficheiro:** `config/config.jsonc` (linha 66)

### 6. Checkout da tag v4.4.0

**Problema:** O `main` do repo está em SPT 4.1 (v5.0.0), incompatível com 4.0.13.

**Fix:** Checkout para `v4.4.0` (última versão com target 4.0.13). A v5.0.0 tem trader IDs e APIs do 4.1.

### 7. Backup antes de deploy

**Fix:** Backup completo da DLL + config originais → `D:\Projectos\Temp\CNN-Containers-backup-20260831\`
