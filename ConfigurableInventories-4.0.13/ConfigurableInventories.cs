using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.IO;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using IoPath = System.IO.Path;

namespace ConfigurableInventories;

public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "com.harmer.configurableinventories";
    public override string Name { get; init; } = "Configurable Inventories";
    public override string Author { get; init; } = "Harmer";
    public override List<string>? Contributors { get; init; } = ["Super"];
    public override SemanticVersioning.Version Version { get; init; } = new("1.6.1");
    public override SemanticVersioning.Range SptVersion { get; init; } = new("~4.0.0");
    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; }
    public override string License { get; init; } = "MIT";
}

// --- Config models (mirror the original JSONC structure) ---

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

    public bool IsEnabled(string category) => category switch
    {
        "backpacks" => Backpacks,
        "cases" => Cases,
        "plateCarriers" => PlateCarriers,
        "pockets" => Pockets,
        "rigs" => Rigs,
        "secureContainers" => SecureContainers,
        _ => false
    };
}

// --- Loader ---

[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 10)]
public class ConfigurableInventoriesLoader(
    ISptLogger<ConfigurableInventoriesLoader> logger,
    ModHelper modHelper,
    DatabaseService databaseService) : IOnLoad
{
    private static readonly string[] Categories = ["backpacks", "cases", "plateCarriers", "pockets", "rigs", "secureContainers"];

    // Same grid prototype the original JS mod used
    private const string GridProto = "55d329c24bdc2d892f8b4567";

    private static readonly JsonSerializerOptions JsoncOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    public Task OnLoad()
    {
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var configDir = IoPath.Combine(pathToMod, "config");
        var items = databaseService.GetItems();

        // Which categories are enabled?
        var enabled = DeserializeFile<EnabledCategoriesConfig>(IoPath.Combine(configDir, "inventoriesEnabled.jsonc"));

        // Flatten all enabled category configs into one list, same as the original JS .flat()
        var toProcess = new List<InventoryItemConfig>();
        foreach (var category in Categories)
        {
            if (enabled is not null && !enabled.IsEnabled(category)) continue;

            var categoryFile = IoPath.Combine(configDir, $"{category}.jsonc");
            var list = DeserializeFile<List<InventoryItemConfig>>(categoryFile);
            if (list is not null) toProcess.AddRange(list);
        }

        var changed = 0;
        var missing = 0;
        foreach (var cfg in toProcess)
        {
            if (!items.TryGetValue(new MongoId(cfg.ItemId), out var tpl) || tpl?.Properties is null)
            {
                missing++;
                logger.Warning($"[ConfigurableInventories] Item not found in DB: {cfg.ItemId} ({cfg.Name ?? "?"})");
                continue;
            }

            ProcessItem(tpl, cfg);
            changed++;
        }

        logger.Info($"[ConfigurableInventories@1.6.1] Loaded successfully. {changed} items processed, {missing} not found.");
        return Task.CompletedTask;
    }

    // Direct port of processItems() from the original mod.ts
    private void ProcessItem(TemplateItem tpl, InventoryItemConfig cfg)
    {
        var props = tpl.Properties!;

        // GridLayoutName / RigLayoutName = layout (original sets both unconditionally)
        props.GridLayoutName = cfg.Layout;
        props.RigLayoutName = cfg.Layout;

        // TemplateItemProperties.Grids is IEnumerable<Grid> in SPT 4.0.13 - work on a copy
        var grids = props.Grids?.ToList() ?? [];

        for (var g = 0; g < cfg.Grid.Count; g++)
        {
            var cell = cfg.Grid[g];

            // Original: if (!_props.Grids[g]) -> create a 1x1 default grid at that index
            if (grids.Count <= g)
            {
                grids.Add(new Grid
                {
                    Id = new MongoId(),
                    Name = (g + 1).ToString(),
                    Parent = tpl.Id,
                    Prototype = new MongoId(GridProto),
                    Properties = new GridProperties
                    {
                        CellsH = 1,
                        CellsV = 1,
                        Filters = [],
                        MinCount = 0,
                        MaxCount = 0,
                        MaxWeight = 0,
                        IsSortingTable = false
                    }
                });
            }

            var gridProps = grids[g].Properties;
            if (gridProps is null) continue;

            gridProps.CellsH = cell.Horizontal;
            gridProps.CellsV = cell.Vertical;
            if (cfg.RemoveFilters) gridProps.Filters = [];
        }

        // Original: layout === "" -> drop grids flagged with -1 dimensions (marked for removal)
        if (string.IsNullOrEmpty(cfg.Layout))
        {
            grids = grids
                .Where(gr => gr.Properties is null || (gr.Properties.CellsH != -1 && gr.Properties.CellsV != -1))
                .ToList();
        }

        props.Grids = grids;
    }

    private T? DeserializeFile<T>(string filePath) where T : class
    {
        try
        {
            if (!File.Exists(filePath))
            {
                logger.Warning($"[ConfigurableInventories] Config not found: {filePath}");
                return null;
            }
            return JsonSerializer.Deserialize<T>(File.ReadAllText(filePath), JsoncOptions);
        }
        catch (Exception ex)
        {
            logger.Error($"[ConfigurableInventories] Failed to parse {filePath}: {ex.Message}");
            return null;
        }
    }
}