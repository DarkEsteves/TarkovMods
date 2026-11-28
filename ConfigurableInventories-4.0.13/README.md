# ConfigurableInventories — SPT 4.0.13

Conversão do mod **ConfigurableInventories** (Harmer) de JS (SPT 3.11+) para C# (SPT 4.0.13).

## O que foi mudado

- **Linguagem:** TypeScript/JavaScript → C# completo
- **APIs:** Removidas dependências de APIs 3.x (VFS, etc.) → APIs nativas 4.0.13 (`DatabaseService`, `ModHelper`, `ISptLogger`)
- **Lifecycle:** `IOnLoad` com retorno `Task`
- **.csproj:** Novo projeto SDK-style (`net9.0`) com pacotes NuGet do SPT 4.0.13
- **Configs:** 7 JSONCs copiados do mod original (inalterados)

## Categorias suportadas

- Backpacks
- Cases
- Plate Carriers
- Pockets
- Rigs
- Secure Containers

## Instalar

1. Compilar: `dotnet build -c Release`
2. Copiar `ConfigurableInventories.dll` + pasta `config` para `J:\Jogos\SPT-4.0.13\SPT\user\mods\ConfigurableInventories\`
3. Reiniciar server SPT

## Build

```
net9.0 | 0 Errors | 6 Warnings (nullable, inofensivos)
```
