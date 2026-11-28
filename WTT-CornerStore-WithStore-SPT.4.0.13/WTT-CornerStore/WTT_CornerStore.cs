using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils.Cloners;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Routers;
using SPTarkov.Server.Core.Servers;
using WTTServerCommonLib.Services;
using Path = System.IO.Path;
using Range = SemanticVersioning.Range;

namespace WTT_CornerStore
{
    public record ModMetaData : AbstractModMetadata
    {
        public override string ModGuid { get; init; } = "com.libertypiratewtt.cornerstore";
        public override string Name { get; init; } = "WTT - Corner Store";
        public override string Author { get; init; } = "RockaHorse & DarkEsteves";
        public override SemanticVersioning.Version Version { get; init; } = new("1.1.0");
        public override Range SptVersion { get; init; } = new("~4.0.13");
        public override string License { get; init; } = "MIT";
        public override bool? IsBundleMod { get; init; } = true;
        public override List<string>? Contributors { get; init; } = null;
        public override List<string>? Incompatibilities { get; init; } = null;
        public override Dictionary<string, Range>? ModDependencies { get; init; } = null;
        public override string? Url { get; init; } = null;
    }

    // ============================================================
    // Item Creator - Registers WTT items in database
    // ============================================================
    [Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 2)]
    public class WttItemCreator(
        ISptLogger<WttItemCreator> logger,
        DatabaseService databaseService,
        ICloner cloner,
        WTTCustomLocaleService customLocaleService
    ) : IOnLoad
    {
        public async Task OnLoad()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var modFolder = Path.GetDirectoryName(assembly.Location)!;
            var itemsPath = Path.Combine(modFolder, "db", "Items", "Consumables");

            // Register custom locales first
            await customLocaleService.CreateCustomLocales(assembly);

            if (!Directory.Exists(itemsPath))
            {
                logger.Warning("[WTT-CornerStore] Items path not found: " + itemsPath);
                return;
            }

            var jsonFiles = Directory.GetFiles(itemsPath, "*.json");
            var tables = databaseService.GetTables();
            var itemsAdded = 0;

            foreach (var jsonFile in jsonFiles)
            {
                try
                {
                    var json = File.ReadAllText(jsonFile);
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var items = JsonSerializer.Deserialize<Dictionary<string, WttItem>>(json, options);
                    if (items == null) continue;

                    foreach (var (itemId, itemConfig) in items)
                    {
                        if (!tables.Templates.Items.TryGetValue(itemConfig.ItemTplToClone, out var template))
                        {
                            logger.Warning("[WTT-CornerStore] Template not found: " + itemConfig.ItemTplToClone + " for item " + itemId);
                            continue;
                        }

                        var newItem = cloner.Clone(template);
                        newItem.Id = itemId;
                        newItem.Parent = itemConfig.ParentId;

                        if (itemConfig.OverrideProperties != null)
                        {
                            SetProperty(newItem, "Weight", itemConfig.OverrideProperties.Weight);
                            SetProperty(newItem, "MaxResource", itemConfig.OverrideProperties.MaxResource);
                            SetProperty(newItem, "Prefab", itemConfig.OverrideProperties.PrefabPath);
                            SetProperty(newItem, "UsePrefab", itemConfig.OverrideProperties.UsePrefabPath);
                        }

                        if (tables.Templates.Items.TryAdd(itemId, newItem))
                        {
                            itemsAdded++;

                            // Register prices
                            if (itemConfig.FleaPriceRoubles > 0)
                                tables.Templates.Prices[itemId] = itemConfig.FleaPriceRoubles;
                            else if (itemConfig.HandbookPriceRoubles > 0)
                                tables.Templates.Prices[itemId] = itemConfig.HandbookPriceRoubles;

                            if (itemConfig.HandbookPriceRoubles > 0)
                            {
                                tables.Templates.Handbook.Items.Add(new HandbookItem
                                {
                                    Id = itemId,
                                    Price = itemConfig.HandbookPriceRoubles
                                });
                            }

                            // Register names in all locales (fallback to en)
                            if (itemConfig.Locales != null)
                            {
                                foreach (var (localeKey, localeKvP) in tables.Locales.Global)
                                {
                                    if (!itemConfig.Locales.TryGetValue(localeKey, out var localeData))
                                    {
                                        if (!itemConfig.Locales.TryGetValue("en", out localeData))
                                            continue;
                                    }

                                    try
                                    {
                                        var dict = localeKvP.Value;
                                        if (dict != null)
                                        {
                                            dict[$"{itemId} Name"] = localeData.Name;
                                            dict[$"{itemId} ShortName"] = localeData.ShortName;
                                            dict[$"{itemId} Description"] = localeData.Description;
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        logger.Warning($"[WTT-CornerStore] Locale registration failed for {itemId} ({localeKey}): {ex.Message}");
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.Critical("[WTT-CornerStore] Error processing " + Path.GetFileName(jsonFile), ex);
                }
            }

            logger.Success("[WTT-CornerStore] Added " + itemsAdded + " items to database.");
        }

        private void SetProperty(TemplateItem item, string propName, object? value)
        {
            if (value == null) return;
            var prop = item.GetType().GetProperty(propName);
            if (prop != null && prop.CanWrite)
                prop.SetValue(item, value);
        }
    }

    // ============================================================
    // Le Cheff Trader - Creates the trader with all WTT items
    // ============================================================
    public sealed class LeCheffModConfig
    {
        public double ItemPriceMultiplier { get; set; } = 1.0;
        public int TraderRefreshMin { get; set; } = 3600;
        public int TraderRefreshMax { get; set; } = 10800;
        public bool AddTraderToFlea { get; set; } = true;
        public bool RandomizeBuyRestriction { get; set; } = false;
        public bool RandomizeStockAvailable { get; set; } = false;
        public int OutOfStockChance { get; set; } = 25;
        public int BuyRestrictionMax { get; set; } = 100;
        public int StockAvailable { get; set; } = 100;
        public List<string> IgnoreList { get; set; } = [];
    }

    public static class ConfigRegistration
    {
        public static LeCheffModConfig Load(string modFolderPath)
        {
            var path = System.IO.Path.Combine(modFolderPath, "config.json");
            if (!File.Exists(path))
            {
                var defaults = new LeCheffModConfig();
                File.WriteAllText(path, JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true }));
                return defaults;
            }
            return JsonSerializer.Deserialize<LeCheffModConfig>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new LeCheffModConfig();
        }
    }

    [Injectable]
    public sealed class AddCustomTraderHelper(
        ISptLogger<AddCustomTraderHelper> logger,
        ICloner cloner,
        DatabaseService databaseService)
    {
        public void SetTraderUpdateTime(TraderConfig traderConfig, TraderBase baseJson, int refreshTimeSecondsMin, int refreshTimeSecondsMax)
        {
            var traderRefreshRecord = new UpdateTime
            {
                TraderId = baseJson.Id,
                Seconds = new MinMax<int>(refreshTimeSecondsMin, refreshTimeSecondsMax)
            };
            traderConfig.UpdateTime.Add(traderRefreshRecord);
        }

        public void AddTraderWithEmptyAssortToDb(TraderBase traderDetailsToAdd)
        {
            var emptyTraderItemAssortObject = new TraderAssort
            {
                Items = [],
                BarterScheme = new Dictionary<MongoId, List<List<BarterScheme>>>(),
                LoyalLevelItems = new Dictionary<MongoId, int>()
            };

            var traderDataToAdd = new Trader
            {
                Assort = emptyTraderItemAssortObject,
                Base = cloner.Clone(traderDetailsToAdd)!,
                QuestAssort = new()
                {
                    { "Started", new() },
                    { "Success", new() },
                    { "Fail", new() }
                },
                Dialogue = []
            };

            if (!databaseService.GetTables().Traders.TryAdd(traderDetailsToAdd.Id, traderDataToAdd))
                logger.Warning($"[WTT-CornerStore] Failed to add trader {traderDetailsToAdd.Id}");
        }

        public void AddTraderToLocales(TraderBase baseJson, string firstName, string description)
        {
            var locales = databaseService.GetTables().Locales.Global;
            var newTraderId = baseJson.Id;
            var fullName = baseJson.Name;
            var nickName = baseJson.Nickname;
            var location = baseJson.Location;

            foreach (var (localeKey, localeKvP) in locales)
            {
                localeKvP.AddTransformer(data =>
                {
                    data ??= new Dictionary<string, string>();
                    data[$"{newTraderId} FullName"] = fullName ?? "";
                    data[$"{newTraderId} FirstName"] = firstName;
                    data[$"{newTraderId} Nickname"] = nickName ?? "";
                    data[$"{newTraderId} Location"] = location ?? "";
                    data[$"{newTraderId} Description"] = description;
                    return data;
                });
            }
        }
    }

    [Injectable]
    public sealed class FluentTraderAssortCreator(
        DatabaseService databaseService,
        ISptLogger<FluentTraderAssortCreator> logger)
    {
        private readonly List<Item> itemsToSell = [];
        private readonly Dictionary<MongoId, List<List<BarterScheme>>> barterScheme = new();
        private readonly Dictionary<MongoId, int> loyaltyLevel = new();

        public FluentTraderAssortCreator CreateSingleAssortItem(MongoId itemTpl, int buyLimit)
        {
            var item = new Item
            {
                Id = new MongoId(),
                Template = itemTpl,
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = new Upd
                {
                    UnlimitedCount = false,
                    StackObjectsCount = buyLimit,
                    BuyRestrictionMax = buyLimit,
                    BuyRestrictionCurrent = 0,
                    SpawnedInSession = true
                }
            };
            itemsToSell.Add(item);
            return this;
        }

        public FluentTraderAssortCreator SetStockCount(int stock)
        {
            if (itemsToSell.Count > 0)
                itemsToSell[^1].Upd!.StackObjectsCount = stock;
            return this;
        }

        public FluentTraderAssortCreator AddMoneyCost(MongoId currency, int amount)
        {
            if (itemsToSell.Count > 0)
                barterScheme[itemsToSell[^1].Id] = [[new BarterScheme { Count = amount, Template = currency }]];
            return this;
        }

        public FluentTraderAssortCreator AddLoyaltyLevel(int level)
        {
            if (itemsToSell.Count > 0)
                loyaltyLevel[itemsToSell[^1].Id] = level;
            return this;
        }

        public void Export(MongoId traderId)
        {
            var traders = databaseService.GetTables().Traders;
            if (!traders.TryGetValue(traderId, out var trader))
            {
                logger.Warning($"[WTT-CornerStore] Trader {traderId} not found");
                Reset();
                return;
            }

            if (itemsToSell.Count == 0)
            {
                Reset();
                return;
            }

            var rootId = itemsToSell[0].Id;
            trader.Assort.Items.AddRange(itemsToSell);
            if (barterScheme.TryGetValue(rootId, out var scheme))
                trader.Assort.BarterScheme[rootId] = scheme;
            if (loyaltyLevel.TryGetValue(rootId, out var level))
                trader.Assort.LoyalLevelItems[rootId] = level;
            Reset();
        }

        private void Reset()
        {
            itemsToSell.Clear();
            barterScheme.Clear();
            loyaltyLevel.Clear();
        }
    }

    [Injectable(TypePriority = OnLoadOrder.PostDBModLoader + 5)]
    public sealed class LeCheffMainLoad(
        ModHelper modHelper,
        ImageRouter imageRouter,
        ConfigServer configServer,
        DatabaseService databaseService,
        AddCustomTraderHelper traderHelper,
        FluentTraderAssortCreator assortCreator,
        ISptLogger<LeCheffMainLoad> logger) : IOnLoad
    {
        private const string FoodCategory = "5448e8d04bdc2ddf718b4569";
        private const string DrinkCategory = "5448e8d64bdc2dce718b4568";

        public Task OnLoad()
        {
            var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            var config = ConfigRegistration.Load(pathToMod);
            var traderBase = modHelper.GetJsonDataFromFile<TraderBase>(pathToMod, "data/base.json");
            var explicitItems = modHelper.GetJsonDataFromFile<List<MongoId>>(pathToMod, "data/provision-items.json");

            imageRouter.AddRoute(traderBase.Avatar!.Replace(".jpg", ""), Path.Combine(pathToMod, "data/res/le-cheff.jpg"));

            var traderConfig = configServer.GetConfig<TraderConfig>();
            var ragfairConfig = configServer.GetConfig<RagfairConfig>();
            traderHelper.SetTraderUpdateTime(traderConfig, traderBase, config.TraderRefreshMin, config.TraderRefreshMax);
            ragfairConfig.Traders.TryAdd(traderBase.Id, config.AddTraderToFlea);
            traderHelper.AddTraderWithEmptyAssortToDb(traderBase);
            traderHelper.AddTraderToLocales(traderBase, "Le Cheff", "Food and drink for surviving Tarkov.");

            var tables = databaseService.GetTables();
            var dynamicItems = tables.Templates.Items.Values
                .Where(item => item.Parent == FoodCategory || item.Parent == DrinkCategory)
                .Select(item => item.Id);

            var allItems = dynamicItems
                .Concat(explicitItems)
                .Where(itemId => !config.IgnoreList.Contains(itemId.ToString()))
                .Where(itemId => tables.Templates.Items.ContainsKey(itemId))
                .Distinct()
                .OrderBy(itemId => itemId.ToString())
                .ToList();

            logger.Success($"[WTT-CornerStore] Total items to sell: {allItems.Count}");

            foreach (var itemId in allItems)
            {
                var buyLimit = config.RandomizeBuyRestriction
                    ? Random.Shared.Next(1, Math.Max(2, config.BuyRestrictionMax + 1))
                    : Math.Max(1, config.BuyRestrictionMax);

                var stock = Math.Min(Math.Max(0, config.StockAvailable), buyLimit);
                if (config.RandomizeStockAvailable)
                {
                    var outOfStock = Random.Shared.Next(1, 101) <= Math.Clamp(config.OutOfStockChance, 0, 100);
                    if (outOfStock)
                    {
                        stock = 1;
                        buyLimit = 0;
                    }
                    else
                    {
                        stock = Random.Shared.Next(1, buyLimit + 1);
                    }
                }

                double basePrice;
                if (tables.Templates.Prices.TryGetValue(itemId, out var templatePrice))
                    basePrice = templatePrice;
                else
                    basePrice = tables.Templates.Handbook.Items.Find(item => item.Id == itemId)?.Price ?? 1;

                var price = Math.Max(1, (int)Math.Round(basePrice * config.ItemPriceMultiplier));

                assortCreator
                    .CreateSingleAssortItem(itemId, buyLimit)
                    .SetStockCount(stock)
                    .AddMoneyCost(new MongoId("5449016a4bdc2d6f028b456f"), price)
                    .AddLoyaltyLevel(1)
                    .Export(traderBase.Id);
            }

            logger.Success("[WTT-CornerStore] Le Cheff trader ready!");
            return Task.CompletedTask;
        }
    }

    // ============================================================
    // JSON Models for WTT Items
    // ============================================================
    public class WttItem
    {
        public string ItemTplToClone { get; set; } = "";
        public string ParentId { get; set; } = "";
        public string HandbookParentId { get; set; } = "";
        public WttOverrideProperties? OverrideProperties { get; set; }
        public Dictionary<string, WttLocale>? Locales { get; set; }
        public int FleaPriceRoubles { get; set; }
        public int HandbookPriceRoubles { get; set; }
        public bool AddtoTraders { get; set; }
        public bool AddtoBots { get; set; }
        public bool AddtoStaticLootContainers { get; set; }
        public JsonElement? StaticLootContainer { get; set; }
        public int Probability { get; set; }
    }

    public class WttOverrideProperties
    {
        public bool? ExaminedByDefault { get; set; }
        public double? Weight { get; set; }
        public int? MaxResource { get; set; }
        public string? PrefabPath { get; set; }
        public string? UsePrefabPath { get; set; }
        public Dictionary<string, WttEffect>? EffectsHealth { get; set; }
        public string? StimulatorBuffs { get; set; }
        public int? FoodUseTime { get; set; }
    }

    public class WttEffect { public int Value { get; set; } }
    public class WttLocale { public string Name { get; set; } = ""; public string ShortName { get; set; } = ""; public string Description { get; set; } = ""; }
}
