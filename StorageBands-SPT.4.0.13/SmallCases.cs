using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Services.Mod;

namespace SmallCases;

public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "com.grooveypenguinx.smallcases.spt4";
    public override string Name { get; init; } = "StorageBands";
    public override string Author { get; init; } = "GrooveypenguinX (based on Jehree Case Framework)";
    public override List<string>? Contributors { get; init; }
    public override SemanticVersioning.Version Version { get; init; } = new("1.0.1");
    public override SemanticVersioning.Range SptVersion { get; init; } = new("~4.0.13");
    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; } = true;
    public override string License { get; init; } = "NCSA Open Source";
}

public sealed record CaseConfig
{
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    [JsonPropertyName("item_name")] public string Name { get; init; } = "";
    [JsonPropertyName("item_short_name")] public string ShortName { get; init; } = "";
    [JsonPropertyName("item_description")] public string Description { get; init; } = "";
    [JsonPropertyName("trader")] public string Trader { get; init; } = "";
    [JsonPropertyName("trader_loyalty_level")] public int Loyalty { get; init; }
    [JsonPropertyName("currency")] public string Currency { get; init; } = "";
    [JsonPropertyName("price")] public int Price { get; init; }
    [JsonPropertyName("unlimited_stock")] public bool UnlimitedStock { get; init; }
    [JsonPropertyName("stock_amount")] public int Stock { get; init; }
    [JsonPropertyName("allow_in_slots")] public string[] Slots { get; init; } = [];
    [JsonPropertyName("ExternalSize")] public SizeConfig ExternalSize { get; init; } = new();
    [JsonPropertyName("InternalSize")] public InternalSizeConfig InternalSize { get; init; } = new();
    [JsonPropertyName("included_filter")] public string[] Included { get; init; } = [];
    [JsonPropertyName("excluded_filter")] public string[] Excluded { get; init; } = [];
    [JsonPropertyName("cell_to_apply_filters_to")] public int UniqueCell { get; init; }
    [JsonPropertyName("unique_included_filter")] public string[] UniqueIncluded { get; init; } = [];
    [JsonPropertyName("unique_excluded_filter")] public string[] UniqueExcluded { get; init; } = [];
    [JsonPropertyName("allow_in_secure_containers")] public bool AllowInSecure { get; init; }
    [JsonPropertyName("allow_in_backpacks")] public bool AllowInBackpacks { get; init; }
    [JsonPropertyName("case_allowed_in")] public string[] AllowedIn { get; init; } = [];
    [JsonPropertyName("case_disallowed_in")] public string[] DisallowedIn { get; init; } = [];
    [JsonPropertyName("insurancedisabled")] public bool InsuranceDisabled { get; init; }
    [JsonPropertyName("availableforinsurance")] public bool AvailableForInsurance { get; init; }
    [JsonPropertyName("examinedbydefault")] public bool Examined { get; init; }
    [JsonPropertyName("isunremovable")] public bool Unremovable { get; init; }
    [JsonPropertyName("discardingblock")] public bool DiscardingBlock { get; init; }
    [JsonPropertyName("isundiscardable")] public bool Undiscardable { get; init; }
    [JsonPropertyName("isungivable")] public bool Ungivable { get; init; }
    [JsonPropertyName("discardlimit")] public int DiscardLimit { get; init; }
}
public sealed record SizeConfig
{
    [JsonPropertyName("width")] public int Width { get; init; }
    [JsonPropertyName("height")] public int Height { get; init; }
}
public sealed record InternalSizeConfig
{
    [JsonPropertyName("horizontal_cells")] public int[] Horizontal { get; init; } = [];
    [JsonPropertyName("vertical_cells")] public int[] Vertical { get; init; } = [];
}

[Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 99000)]
public class SmallCasesLoader(
    ModHelper modHelper,
    DatabaseService databaseService,
    CustomItemService customItemService,
    ISptLogger<SmallCasesLoader> logger) : IOnLoad
{
    private const string CloneBase = "5d235bb686f77443f4331278"; // SICC
    private const string SimpleContainer = "5795f317245977243854e041";
    private const string Backpack = "5448e53e4bdc2d60728b4567";
    private const string Secure = "5448bf274bdc2dfc2f8b456a";
    private const string ArmBand = "5b3f15d486f77432d0509248";
    private const string GenericItem = "54009119af1c881c07000029";
    private const string GridProto = "55d720f24bdc2d88028b456d";
    private const string HandbookContainer = "5b5f6fa186f77409407a7eb7";
    private static readonly Dictionary<string, string> Ids = new()
    {
        ["AmmoPouch"] = "92d62782e7641415958b1d2b",
        ["ArmNormal"] = "c0b3c147cb5d7a0181841802",
        ["ArmRedDragon"] = "2b208a6cefeb5e1eab7b17c4",
        ["ArmUnheard"] = "7f127bdcb7e080710db06a3d",
        ["ArmRedDragonOld"] = "2b208a6cefeb5e1eab7b17c5",
        ["ArmWhite"] = "a5c1f0e2d4b6987a1c3e5f70",
        ["ArmRed"] = "b6d2e1f3a5c7098b2d4f6071",
        ["ArmBlue"] = "c7e3f2a4b6d8109c3e5a7182",
        ["ArmGreen"] = "d8f4a3b5c7e9210d4f6b8293",
        ["ArmYellow"] = "e9a5b4c6d8f0321e5a7c9304",
        ["ArmRivals"] = "f0b6c5d7e9a1432f6b8da415",
        ["ArmEvasion"] = "a1c7d6e8f0b2543a7c9eb526",
        ["ArmAlpha"] = "b2d8e7f9a1c3654b8dafc637",
        ["ArmDeadskul"] = "c3e9f8a2b4d4765c9eb0d748",
        ["ArmTrainHard"] = "d4f0a9b3c5e5876d0fc1e859",
        ["ArmLabs"] = "e5a1b0c4d6f6987e1ad2f960",
        ["ArmRFArmy"] = "f6b2c1d5e7a7098f2be3a071",
        ["ArmTerraGroup"] = "a7c3d2e6f8b8109a3cf4b182",
        ["ArmUNTAR"] = "b8d4e3f7a9c9210b4d5e6293",
        ["ArmUSEC"] = "c9e5f4a8b0d0321c5e6f7304",
        ["ArmArena"] = "d0f6a5b9c1e1432d6f708415",
        ["ArmKhorovod"] = "e1a7b6c0d2f2543e7081a526",
        ["ArmPrestige1"] = "f2b8c7d1e3a3654f8192b637",
        ["ArmPrestige2"] = "a3c9d8e2f4b4765a9203c748",
        ["ArmPrestige3"] = "b4d0e9f3a5c5876b0314d859",
        ["ArmPrestige4"] = "c5e1f0a4b6d6987c1425e960",
        ["ArmPrestige5"] = "d6f2a1b5c7e7098d2536f071",
    };
    private static readonly Dictionary<string, string> Traders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["prapor"] = "54cb50c76803fa8b248b4571", ["ragman"] = "5ac3b934156ae10c4430e83c",
        ["therapist"] = "54cb57776803fa99248b456e", ["mechanic"] = "5a7c2eca46aef81a7ca2145d",
        ["skier"] = "58330581ace78e27b8b10cee", ["peacekeeper"] = "5935c25fb3acc3127c3d8cd9",
        ["jaeger"] = "5c0647fdd443bc2504c2d371",
    };
    private static readonly Dictionary<string, string> Currencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gpcoin"] = "5d235b4d86f7742e017bc88a", ["roubles"] = "5449016a4bdc2d6f028b456f",
        ["euros"] = "569668774bdc2da2298b4568", ["dollars"] = "5696686a4bdc2da3298b456a",
    };
    private static readonly Dictionary<string, (string Name, string Short, string Description)> Portuguese = new()
    {
        ["AmmoPouch"] = ("Bolsa pequena para munições", "Bolsa munições", "Uma pequena bolsa para transportar munições."),
        ["ArmNormal"] = ("Braçadeira SPT", "Braçadeira SPT", "Braçadeira com compartimentos de arrumação."),
        ["ArmRedDragon"] = ("Braçadeira BEAR", "BEAR", "Braçadeira Red Dragon com compartimentos de arrumação."),
        ["ArmUnheard"] = ("Braçadeira Unheard", "Unheard", "Braçadeira Unheard com compartimentos de arrumação."),
        ["ArmRedDragonOld"] = ("RedDragon", "RedDragon", "Variante antiga da braçadeira Red Dragon com compartimentos de arrumação."),
        ["ArmWhite"] = ("Braçadeira branca", "Branca", "Braçadeira branca com compartimentos de arrumação."),
        ["ArmRed"] = ("Braçadeira vermelha", "Vermelha", "Braçadeira vermelha com compartimentos de arrumação."),
        ["ArmBlue"] = ("Braçadeira azul", "Azul", "Braçadeira azul com compartimentos de arrumação."),
        ["ArmGreen"] = ("Braçadeira verde", "Verde", "Braçadeira verde com compartimentos de arrumação."),
        ["ArmYellow"] = ("Braçadeira amarela", "Amarela", "Braçadeira amarela com compartimentos de arrumação."),
        ["ArmRivals"] = ("Braçadeira Rivals 2020", "Rivals 2020", "Braçadeira Twitch Rivals 2020 com compartimentos de arrumação."),
        ["ArmEvasion"] = ("Braçadeira Evasion", "Evasion", "Braçadeira Evasion com compartimentos de arrumação."),
        ["ArmAlpha"] = ("Braçadeira Alpha", "Alpha", "Braçadeira Alpha com compartimentos de arrumação."),
        ["ArmDeadskul"] = ("Braçadeira DEADSKUL", "DEADSKUL", "Braçadeira DEADSKUL com compartimentos de arrumação."),
        ["ArmTrainHard"] = ("Braçadeira Train Hard", "Train Hard", "Braçadeira Train Hard com compartimentos de arrumação."),
        ["ArmLabs"] = ("Braçadeira Labs", "Labs", "Braçadeira Labs com compartimentos de arrumação."),
        ["ArmRFArmy"] = ("Braçadeira RFARMY", "RFARMY", "Braçadeira RFARMY com compartimentos de arrumação."),
        ["ArmTerraGroup"] = ("Braçadeira TerraGroup", "TerraGroup", "Braçadeira TerraGroup com compartimentos de arrumação."),
        ["ArmUNTAR"] = ("Braçadeira UNTAR", "UNTAR", "Braçadeira UNTAR com compartimentos de arrumação."),
        ["ArmUSEC"] = ("Braçadeira USEC", "USEC", "Braçadeira USEC com compartimentos de arrumação."),
        ["ArmArena"] = ("Braçadeira ARENA", "ARENA", "Braçadeira ARENA com compartimentos de arrumação."),
        ["ArmKhorovod"] = ("Braçadeira Khorovod", "Khorovod", "Braçadeira Khorovod com compartimentos de arrumação."),
        ["ArmPrestige1"] = ("Braçadeira Prestige 1", "Prestige 1", "Braçadeira Prestige 1 com compartimentos de arrumação."),
        ["ArmPrestige2"] = ("Braçadeira Prestige 2", "Prestige 2", "Braçadeira Prestige 2 com compartimentos de arrumação."),
        ["ArmPrestige3"] = ("Braçadeira Prestige 3", "Prestige 3", "Braçadeira Prestige 3 com compartimentos de arrumação."),
        ["ArmPrestige4"] = ("Braçadeira Prestige 4", "Prestige 4", "Braçadeira Prestige 4 com compartimentos de arrumação."),
        ["ArmPrestige5"] = ("Braçadeira Prestige 5", "Prestige 5", "Braçadeira Prestige 5 com compartimentos de arrumação."),
    };

    public Task OnLoad()
    {
        var root = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var items = databaseService.GetItems();
        if (!items.ContainsKey(new MongoId(CloneBase))) throw new InvalidOperationException("SICC clone template not found");
        var configDir = System.IO.Path.Combine(root, "config");
        var configPaths = Directory.GetFiles(configDir, "itemconfig*.json");
        Array.Sort(configPaths, StringComparer.OrdinalIgnoreCase);
        foreach (var path in configPaths)
        {
            var config = JsonSerializer.Deserialize<CaseConfig>(File.ReadAllText(path))
                ?? throw new InvalidDataException($"Missing case config: {path}");
            Register(config);
        }
        logger.Success($"[aSmallCases] {configPaths.Length} cases registered (visual bundles still require in-game validation).");
        return Task.CompletedTask;
    }

    private void Register(CaseConfig cfg)
    {
        if (!Ids.TryGetValue(cfg.Id, out var itemId)) throw new InvalidDataException($"Unknown case ID: {cfg.Id}");
        if (!Traders.TryGetValue(cfg.Trader, out var traderId) || !Currencies.TryGetValue(cfg.Currency, out var currencyId))
            throw new InvalidDataException($"Unknown trader or currency for {cfg.Id}");
        if (cfg.InternalSize.Horizontal.Length == 0 || cfg.InternalSize.Horizontal.Length != cfg.InternalSize.Vertical.Length
            || cfg.InternalSize.Horizontal.Any(n => n <= 0) || cfg.InternalSize.Vertical.Any(n => n <= 0)
            || cfg.ExternalSize.Width <= 0 || cfg.ExternalSize.Height <= 0 || cfg.Price <= 0 || cfg.Stock < 0)
            throw new InvalidDataException($"Invalid dimensions, price, or stock for {cfg.Id}");
        var grids = new List<Grid>();
        for (var i = 0; i < cfg.InternalSize.Horizontal.Length; i++)
        {
            var unique = cfg.UniqueCell == i + 1; // 1-based selector in the old config
            var included = ParseFilters(unique ? cfg.UniqueIncluded : cfg.Included);
            if (included.Count == 0) included.Add(new MongoId(GenericItem));
            grids.Add(new Grid
            {
                Id = new MongoId().ToString(), Name = $"column{i}", Parent = itemId, Prototype = GridProto,
                Properties = new GridProperties
                {
                    CellsH = cfg.InternalSize.Horizontal[i], CellsV = cfg.InternalSize.Vertical[i],
                    MinCount = 0, MaxCount = 0, MaxWeight = 0, IsSortingTable = false,
                    Filters = [new GridFilter { Filter = included, ExcludedFilter = ParseFilters(unique ? cfg.UniqueExcluded : cfg.Excluded) }],
                }
            });
        }
        // Keep these as SimpleContainer items so the client exposes the Open action.
        // PatchSlots() below still allows the case to be equipped in the ArmBand slot.
        var parent = SimpleContainer;
        var pt = Portuguese[cfg.Id];
        var result = customItemService.CreateItemFromClone(new NewItemFromCloneDetails
        {
            ItemTplToClone = CloneBase, NewId = itemId, ParentId = parent,
            HandbookParentId = HandbookContainer, HandbookPriceRoubles = cfg.Price, FleaPriceRoubles = cfg.Price,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new LocaleDetails { Name = cfg.Name, ShortName = cfg.ShortName, Description = cfg.Description },
                ["pt"] = new LocaleDetails { Name = pt.Name, ShortName = pt.Short, Description = pt.Description },
            },
            OverrideProperties = new TemplateItemProperties
            {
                Name = cfg.Name, ShortName = cfg.ShortName, Description = cfg.Description,
                Prefab = new Prefab { Path = $"{cfg.Id}/case.bundle" },
                Width = cfg.ExternalSize.Width, Height = cfg.ExternalSize.Height, Grids = grids,
                ExaminedByDefault = cfg.Examined, InsuranceDisabled = cfg.InsuranceDisabled,
                IsAlwaysAvailableForInsurance = cfg.AvailableForInsurance, IsUnRemovable = cfg.Unremovable,
                DiscardingBlock = cfg.DiscardingBlock, IsUndiscardable = cfg.Undiscardable,
                IsUngivable = cfg.Ungivable, DiscardLimit = cfg.DiscardLimit,
            }
        });
        if (result.Success != true) throw new InvalidOperationException($"Unable to register {cfg.Id}: {string.Join(", ", result.Errors ?? [])}");
        PatchSlots(new MongoId(itemId), cfg);
        PatchContainers(new MongoId(itemId), cfg);
        var assort = databaseService.GetTrader(new MongoId(traderId))?.Assort
            ?? throw new InvalidOperationException($"Trader missing for {cfg.Id}");
        var assortId = new MongoId();
        assort.Items.Add(new Item
        {
            Id = assortId, Template = new MongoId(itemId), ParentId = "hideout", SlotId = "hideout",
            Upd = new Upd { UnlimitedCount = cfg.UnlimitedStock, StackObjectsCount = Math.Max(1, cfg.Stock),
                BuyRestrictionMax = cfg.Stock == 0 ? 0 : null }
        });
        assort.BarterScheme[assortId] = [[new BarterScheme { Template = new MongoId(currencyId), Count = cfg.Price }]];
        assort.LoyalLevelItems[assortId] = cfg.Loyalty;
        logger.Info($"[aSmallCases] {cfg.Id} registered as {itemId}");
    }

    private void PatchSlots(MongoId id, CaseConfig cfg)
    {
        var inventory = databaseService.GetItems().GetValueOrDefault(new MongoId("55d7217a4bdc2d86028b456d"));
        foreach (var slot in inventory?.Properties?.Slots ?? [])
            if (cfg.Slots.Contains(slot.Name ?? "", StringComparer.OrdinalIgnoreCase))
                foreach (var filter in slot.Properties?.Filters ?? [])
                    (filter.Filter ??= []).Add(id);
    }

    private void PatchContainers(MongoId id, CaseConfig cfg)
    {
        var allowed = ParseFilters(cfg.AllowedIn);
        var disallowed = ParseFilters(cfg.DisallowedIn);
        foreach (var item in databaseService.GetItems().Values)
        {
            if (item.Id == id || item.Properties?.Grids is null) continue;
            var allow = (item.Parent == Secure && cfg.AllowInSecure) || allowed.Contains(item.Id);
            var deny = (item.Parent == Backpack && !cfg.AllowInBackpacks) || disallowed.Contains(item.Id);
            if (!allow && !deny) continue;
            foreach (var grid in item.Properties.Grids)
                foreach (var filter in grid.Properties?.Filters ?? [])
                {
                    if (allow) (filter.Filter ??= []).Add(id);
                    if (deny) (filter.ExcludedFilter ??= []).Add(id);
                }
        }
    }

    private static HashSet<MongoId> ParseFilters(IEnumerable<string>? ids)
    {
        var result = new HashSet<MongoId>();
        foreach (var id in ids ?? [])
            if (!string.IsNullOrWhiteSpace(id) && MongoId.IsValidMongoId(id)) result.Add(new MongoId(id));
        return result;
    }
}
