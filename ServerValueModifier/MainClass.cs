using Greed.Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Server;
using SPTarkov.Server.Core.Utils.Cloners;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using static ServerValueModifier.SVM;
using TraderID = SPTarkov.Server.Core.Models.Enums.Traders;

namespace ServerValueModifier
{
   [Injectable(TypePriority = OnLoadOrder.Preload + 10)]
    public class SVM(ISptLogger<SVM> logger, ModHelper modhelper, TemplateTable templateTable, HideoutConfig hideoutConfig, WeatherConfig weatherConfig, LocaleTable localeTable, RagfairConfig ragfairConfig, SeasonalEventConfig eventConfig, SeasonalEventService seasonalEvent, BotTable botTable, PmcConfig pmcConfig, InRaidConfig inRaidConfig, RagfairConfig fleaconfig, LostOnDeathConfig midcore, AirdropConfig airdropConfig, HealthConfig healthConfig, BotConfig botConfig, LocationConfig locationConfig, LocationTable locationTable, TraderConfig traderConfig, InsuranceConfig insurance, RepairConfig repair, TradersTable tradersTable, QuestConfig questConfig, HideoutTable hideoutTable, GlobalTable globals, ICloner cloner, IEnumerable<IRuntimePatch> patches) : IOnLoad
    {
        public Task OnLoadAsync(CancellationToken cancellationToken)
        {

            try
            {
                MainClass.MainConfig svmcfg = new SVMConfig(modhelper).CallConfig();
                if (svmcfg.PresetVersion > 50) // I need to turn it into a unified check
                {
                    foreach (var patch in patches)
                    {
                        patch.Enable();
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Error($"[SVM] Error applying harmony patches, check the error: {ex.Message}");
                throw;
            }
            try
            {
                //Load Preset
                MainClass.MainConfig svmcfg = new SVMConfig(modhelper).CallConfig();
                if (svmcfg.PresetVersion < 50)
                {
                    throw new InvalidDataException();
                }
                //Creating Ragman offers for SCAV/BP apparels
                DeclareModdedAssort(svmcfg);
                //Predefining modded items to avoid profile "corruption" if certain fields were removed
                Dictionary<SPTarkov.Server.Core.Models.Common.MongoId, TemplateItem> items = templateTable.Items;
                //Creating Pockets here to exist whether section ON or OFF so we won't have an issue when modded item not found if section is off
                TemplateItem custompocket = cloner.Clone(items["627a4e6b255f7527fb05a0f6"]);
                custompocket.Id = "a8edfb0bce53d103d3f62b9b";
                items["a8edfb0bce53d103d3f62b9b"] = custompocket;
                TemplateItem scavcustompocket = cloner.Clone(items["557ffd194bdc2d28148b457f"]);
                scavcustompocket.Id = "a8edfb0bce53d103d3f6219b";
                items["a8edfb0bce53d103d3f6219b"] = scavcustompocket;
                if (svmcfg.Bots.EnableBots)
                {
                    botConfig.WeeklyBoss.Enabled = !svmcfg.Bots.AIChance.DisableWeeklyBoss;
                }
                //Flea section
                if (svmcfg.Fleamarket.EnablePlayerOffers && svmcfg.Fleamarket.EnableFleamarket)
                {
                    ragfairConfig.Dynamic.Blacklist.EnableBsgList = !svmcfg.Fleamarket.DisableBSGList;
                }
                //Sections Initialization
                Sections.Items itemLoad = new(logger, templateTable, globals, svmcfg);
                Sections.Hideout hideoutLoad = new(logger, globals, hideoutConfig, hideoutTable, templateTable, cloner, svmcfg);
                Sections.Prestige prestige = new(logger,  templateTable, modhelper, cloner, svmcfg);
                Sections.Traders tradersLoad = new(logger, globals, templateTable, traderConfig, tradersTable, questConfig, svmcfg);
                Sections.Services servicesLoad = new(logger, globals, cloner, insurance, repair, templateTable, tradersTable, svmcfg);
                Sections.Loot lootLoad = new(logger, airdropConfig, templateTable, locationConfig, locationTable, svmcfg);
                Sections.Bots botload = new(logger, locationTable, botConfig, botTable, svmcfg);
                Sections.Player playerLoad = new(logger, globals, healthConfig, templateTable, svmcfg);
                Sections.Raids raidsload = new(logger, globals, inRaidConfig, midcore, locationTable, traderConfig, templateTable, svmcfg);
                Sections.Fleamarket fleamarketLoad = new(logger, globals, fleaconfig, templateTable, svmcfg);
                Sections.Quests questsLoad = new(logger, templateTable, questConfig, svmcfg);
                Sections.CSM csmLoad = new(logger, templateTable, insurance, svmcfg, cloner);
                Sections.Events eventsLoad = new(logger, templateTable, locationTable, botConfig, svmcfg, modhelper);
                Sections.Scav scavload = new(logger, globals, templateTable, inRaidConfig, locationTable, svmcfg, cloner);
                Sections.PMC pmcload = new(logger, templateTable, pmcConfig, botConfig, botTable, locationTable, svmcfg);
                if (svmcfg.Items.EnableItems) itemLoad.ItemsSection();
                if (svmcfg.Hideout.EnableHideout) hideoutLoad.HideoutSection();
                if (svmcfg.Prestige.EnablePrestige) prestige.PrestigeSection();
                if (svmcfg.Traders.EnableTraders) tradersLoad.TradersSection();
                if (svmcfg.Services.EnableServices) servicesLoad.ServicesSection();
                if (svmcfg.Loot.EnableLoot) lootLoad.LootSection();
                if (svmcfg.Fleamarket.EnableFleamarket) fleamarketLoad.FleamarketSection();
                if (svmcfg.Player.EnablePlayer) playerLoad.PlayerSection();
                if (svmcfg.Bots.EnableBots)
                {
                    botConfig.WeeklyBoss.Enabled = !svmcfg.Bots.AIChance.DisableWeeklyBoss;
                    botload.BotsSection();
                }
                if (svmcfg.Raids.EnableRaids) // Since i moved everything into single pre-load, i need to show the rest of things into section later, TODO.
                {
                    raidsload.RaidsSection();
                    if (svmcfg.Raids.RaidEvents.AITypeOverride)
                    {
                        botConfig.ReplaceScavWith = WildSpawnType.followerTest;//This is just a placeholder to trigger our harmony method to override it with multiple options rather default one type.
                    }
                    weatherConfig.Acceleration = svmcfg.Raids.Timeacceleration;
                    if (svmcfg.Raids.ForceSeason)
                    {
                        switch (svmcfg.Raids.Season)
                        {
                            case 0:
                                weatherConfig.OverrideSeason = Season.SUMMER;
                                break;
                            case 1:
                                weatherConfig.OverrideSeason = Season.AUTUMN;
                                break;
                            case 2:
                                weatherConfig.OverrideSeason = Season.WINTER;
                                break;
                            case 3:
                                weatherConfig.OverrideSeason = Season.SPRING;
                                break;
                            case 4:
                                weatherConfig.OverrideSeason = Season.STORM;
                                break;
                        }
                    }
                    questConfig.ShowNonSeasonalEventQuests = svmcfg.Raids.RaidEvents.NonSeasonalQuests;
                    eventConfig.EnableSeasonalEventDetection = !svmcfg.Raids.RaidEvents.DisableEvents;
                    if (svmcfg.Raids.RaidEvents.Christmas && !svmcfg.Raids.RaidEvents.DisableEvents)//Avoid forcing events if we want to avoid detecting them as well
                                                                                                    //UPD: Pushed them outside the events method 
                                                                                                    //Because we'll re-utilize the events inside routes and those would be problematic to call later in the process
                    {
                        seasonalEvent.ForceSeasonalEvent(SeasonalEventType.Christmas);
                    }
                    if (svmcfg.Raids.RaidEvents.Halloween && !svmcfg.Raids.RaidEvents.DisableEvents)
                    {
                        seasonalEvent.ForceSeasonalEvent(SeasonalEventType.Halloween);
                    }
                    eventsLoad.EventsSection();

                }
                if (svmcfg.Quests.EnableQuests) questsLoad.QuestSection();
                if (svmcfg.CSM.EnableCSM) csmLoad.CSMSection();
                if (svmcfg.Scav.EnableScav) scavload.ScavSection();
                if (svmcfg.PMC.EnablePMC) pmcload.PMCSection();

                string[] funnitext = System.IO.File.ReadAllText(System.IO.Path.Combine( modhelper.GetAbsolutePathToModFolder(), "Misc", "MOTD.txt")).Split("\n"); //System.IO.File.ReadAllText(System.IO.Path.Combine(ffolder, "Misc", "MOTD.txt")).Split("\n");
                Random rnd = new Random();
                logger.LogWithColor("[SVM] Initialization complete. " + funnitext[rnd.Next(0, funnitext.Length)], Spectre.Console.Color.Blue);
                logger.LogWithColor("[SVM] Preset - " + new SVMConfig(modhelper).ServerMessage()!["CurrentlySelectedPreset"] + " - successfully loaded", Spectre.Console.Color.Blue);
            }
            catch (FileNotFoundException)
            {
                logger.Error("[SVM] Initialization cancelled: Preset or/and Loader is not found or null\nBe sure you clicked Save and Apply in Greed.exe\nMod is disabled");
            }
            catch (InvalidDataException)
            {
                logger.Error("[SVM] Initialization cancelled: The preset you're trying to load either corrupted or outdated. Create a new one");
            }
            catch (Exception ex)
            {
                logger.Error("[SVM] Initialization failed. Check the error: " + ex);
            }
            return Task.CompletedTask;
        }
        //Forming all the data to shove into
        public record Upper(string UpperUid, string TraderKitUid, string SuiteUid, string Body, string Hands,
        string Name, string Description);
        public record Lower(string LowerUid, string TraderKitUid, string Feet,
                            string Name, string Description);
        public record Apparel(List<Upper> ApparelUpper, List<Lower> ApparelLower);
        public class LocaleEntry
        {
            public required string Name { get; set; }
            public required string Description { get; set; }
        }
        public void DeclareModdedAssort(MainClass.MainConfig svmcfg)
        {
            string apparelfile = modhelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            var apparel = JsonSerializer.Deserialize<Apparel>(
            File.ReadAllText(System.IO.Path.Combine(apparelfile, "Misc", "Apparel.json")), // full path to apparel.json in your mod folder
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            foreach (var u in apparel.ApparelUpper)
            {
                CreateUpperSuitAndAddIntoAssort(u.UpperUid, u.Body, u.Hands, u.TraderKitUid, u.Name, u.Description, svmcfg);// 5.0, no more doohickey
            }

            foreach (var l in apparel.ApparelLower)
            {
                CreateLowerSuitAndAddIntoAssort(l.LowerUid, l.Feet, l.TraderKitUid, l.Name, l.Description, svmcfg);
            }
        }

        public void CreateUpperSuitAndAddIntoAssort(MongoId upKitID, MongoId body, MongoId hands, MongoId tradeUpperUID, string name, string desc, MainClass.MainConfig cfg)
        {
            var suits = templateTable.Customization;//Maybe i shouldn't call them here, TODO
            var traders = tradersTable;
            var locales = localeTable.Global;  //databaseService.GetTables().Locales.Global;
            Suit upperassort = cloner.Clone(traders[TraderID.RAGMAN].Suits[1]);//Example we're using - Contractor BEAR Upper
            CustomizationItem? uppercustom = cloner.Clone(suits["5d1f60ae86f7744bcc04998b"]);
            uppercustom.Id = upKitID; 
            uppercustom.Properties.Body = body;
            uppercustom.Properties.Hands = hands;
            upperassort.Id = tradeUpperUID;
            upperassort.SuiteId = upKitID;

            if (cfg.Services.ScavClothes)
            {
                traders[TraderID.RAGMAN].Suits.Add(upperassort);
            }
            suits[upKitID] = uppercustom;
            foreach (var langs in localeTable.Global)
            {
                if (localeTable.Global.TryGetValue(langs.Key, out var lazyloadedValue))
                {
                    lazyloadedValue.AddTransformer(lazyloadedLocaleData =>
                    {
                        lazyloadedLocaleData.Add(upKitID + " Name", name);
                        lazyloadedLocaleData.Add(upKitID + " Description", desc);
                        return lazyloadedLocaleData;
                    });
                }
            }
        }
        public void CreateLowerSuitAndAddIntoAssort(MongoId lowKitID, MongoId feet, MongoId tradeLowerUID, string name, string desc, MainClass.MainConfig cfg)
        {
            var suits = templateTable.Customization;//Maybe i shouldn't call them here, TODO
            var traders = tradersTable;
            var locales = localeTable.Global;

            Suit lowerassort = cloner.Clone(traders[TraderID.RAGMAN].Suits[1]);//
            CustomizationItem? lowercustom = cloner.Clone(suits["66043e047502eca33a08cad6"]);
            lowercustom.Id = lowKitID;
            lowercustom.Properties.Feet = feet;
            lowerassort.Id = tradeLowerUID;
            lowerassort.SuiteId = lowKitID;
            if (cfg.Services.ScavClothes)
            {
                traders[TraderID.RAGMAN].Suits.Add(lowerassort);
            }
            suits[lowKitID] = lowercustom;
            foreach (var langs in localeTable.Global)
            {
                if (localeTable.Global.TryGetValue(langs.Key, out var lazyloadedValue))
                {
                    lazyloadedValue.AddTransformer(lazyloadedLocaleData =>
                    {
                        lazyloadedLocaleData.Add(lowKitID + " Name", name);
                        lazyloadedLocaleData.Add(lowKitID + " Description", desc);
                        return lazyloadedLocaleData;
                    });
                }
            }
        }
    }

    [Injectable(TypePriority = OnLoadOrder.Preload+1000)]
    public class SVMPostLoad(ISptLogger<SVM> logger, TemplateTable templateTable, CoreConfig coreConfig, PmcChatResponseConfig chatConfig, RagfairConfig ragfairConfig, TraderConfig traderConfig, TradersTable traderstable, GlobalTable globaltable, ModHelper modhelper, ICloner _cloner) : IOnLoad
    {
        public Task OnLoadAsync(CancellationToken cancellationToken) //Separation of custom section for sake to load last in attempt to work with any possible values (including modded ones) after all changes.
        {
            try
            {

                //Load Preset
                MainClass.MainConfig svmcfg = new SVMConfig(modhelper).CallConfig();
                if (svmcfg.PresetVersion < 50)
                {
                    throw new InvalidDataException();
                }
                Sections.Advanced advLoad = new(logger, templateTable, coreConfig, chatConfig, ragfairConfig, traderConfig, traderstable, globaltable, svmcfg, _cloner);
                if (svmcfg.Custom.EnableCustom)
                {
                    logger.LogWithColor("[SVM] Advanced Section is enabled", Spectre.Console.Color.Magenta);
                    advLoad.ItemChangerSection();
                }
                return Task.CompletedTask;
            }
            catch // Currently no logging on this since we have them in the method itself? debug/tests required
            {
                return Task.CompletedTask;
            }
        }
    }
}
