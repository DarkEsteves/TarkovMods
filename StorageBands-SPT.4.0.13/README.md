# StorageBands — SPT 4.0.13

Server-side C# mod for SPT 4.0.13 that turns vanilla armbands into small storage cases while keeping the original armband slot compatibility.

## Features

- 26 vanilla armband variants available as separate storage items.
- `AmmoPouch` with a 4×5 internal grid.
- Armbands with three internal sections: `2×2`, `1×2` and `1×2`.
- Armbands remain compatible with the `ArmBand` slot.
- The items use the vanilla armband visuals through dedicated bundles.
- `AmmoPouch`: Prapor loyalty level 3, 100 GP Coins.
- Armbands: 50 GP Coins each.
- Configuration is read from the `config/itemconfig*.json` files.

## Build

Requires the .NET 9 SDK and SPTarkov 4.0.13 packages.

```bash
dotnet build SmallCases.csproj -c Release
```

The project copies the configuration files, manifest and bundles to the build output. The SPT installation path is not hardcoded in the project file; the SPTarkov NuGet packages provide the server references.

## Installation

Copy the contents of the compiled mod into:

```text
SPT/user/mods/StorageBands/
```

The release package already contains the required `StorageBands.dll`, `config/`, `bundles/` and `bundles.json` files.

## Configuration

Edit the relevant file in `config/` before starting the SPT server. Each item has its own `itemconfig*.json` file. Do not change an item's `id` after it has been used in a profile.

## Créditos / Credits

- Original aSmallCases concept and SPT port lineage: GrooveypenguinX.
- Case framework lineage: Jehree.
- StorageBands SPT 4.0.13 adaptation and fixes: DarkEsteves.

## Português

Mod de servidor em C# para o SPT 4.0.13 que transforma as braçadeiras vanilla em pequenos espaços de armazenamento, mantendo a compatibilidade com o slot original `ArmBand`.

As configurações estão em `config/itemconfig*.json`. A `AmmoPouch` custa 100 GP Coins no Prapor nível 3; as braçadeiras custam 50 GP Coins e usam grelhas internas `2×2`, `1×2` e `1×2`.
