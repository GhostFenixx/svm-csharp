using Greed.Models;
using SPTarkov.Common.Extensions;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using static System.Net.Mime.MediaTypeNames;

namespace ServerValueModifier.Sections
{
    internal class Events(ISptLogger<SVM> logger, TemplateTable templateTable, LocationTable locs, BotConfig botconfig, MainClass.MainConfig svmconfig, ModHelper modhelper)
    {
        public void EventsSection()
        {
            // init
            string wavesfile = modhelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            JsonNode loadName = JsonNode.Parse(File.ReadAllText( Path.Combine(wavesfile, "Misc", "Waves.json")));//This is for more complex setups with guards

            if (svmconfig.Raids.RaidEvents.KillaFactory)//Easier to create a standalone wave than finding existing one and editing follower, also handy if we want it to be a chance
            {
                locs.Factory4Day.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", svmconfig.Raids.RaidEvents.KillaFactoryChance, locs.Factory4Day.Base.OpenZones, "followerBully", "0"));
                locs.Factory4Night.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", svmconfig.Raids.RaidEvents.KillaFactoryChance, locs.Factory4Night.Base.OpenZones, "followerBully", "0"));
            }

            if (svmconfig.Raids.RaidEvents.TagillaInterchange)//Funny i said that above and haven't altered this one, however there is a reason - this way they spawn close to each other and actually stick together
            {
                foreach (var bosses in locs.Interchange.Base.BossLocationSpawn)
                {
                    if (bosses.BossName == "bossKilla")
                    {
                        bosses.BossEscortAmount = "1";
                        bosses.BossEscortType = "bossTagilla";
                    }
                }
            }

            if (svmconfig.Raids.RaidEvents.BossesOnReserve)
            {
                locs.RezervBase.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", 100, locs.RezervBase.Base.OpenZones, "followerBully", "0"));
                locs.RezervBase.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossTagilla", 100, locs.RezervBase.Base.OpenZones, "followerBully", "0"));
                locs.RezervBase.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossSanitar", 100, locs.RezervBase.Base.OpenZones, "followerSanitar", "2"));
                locs.RezervBase.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKojaniy", 100, locs.RezervBase.Base.OpenZones, "followerKojaniy", "2"));
                locs.RezervBase.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossBully", 100, locs.RezervBase.Base.OpenZones, "followerBully", "4"));
                //JsonNode loadName = JsonNode.Parse(File.ReadAllText("Waves.json"));//Hello Archangel, TODO full refactor so lacy's eyes won't burn seeing json usage. 
                if (svmconfig.Raids.RaidEvents.IncludeStreetBosses)
                {
                    BossLocationSpawn kaban = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Kaban"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                    BossLocationSpawn kolontay = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Kolontay"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                    kolontay.BossZone = locs.RezervBase.Base.OpenZones;
                    kaban.BossZone = locs.RezervBase.Base.OpenZones;
                    locs.RezervBase.Base.BossLocationSpawn.Add(kolontay); 
                    locs.RezervBase.Base.BossLocationSpawn.Add(kaban);
                }
            }

            if (svmconfig.Raids.RaidEvents.BossesOnHealthResort)
            {
                BossLocationSpawn glukhar = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Glukhar"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                BossLocationSpawn kaban = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Kaban"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                BossLocationSpawn kolontay = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Kolontay"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                BossLocationSpawn goons = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Goons"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                goons.BossZone = "ZoneSanatorium1,ZoneSanatorium2";
                kaban.BossZone = "ZoneSanatorium1,ZoneSanatorium2";
                kolontay.BossZone = "ZoneSanatorium1,ZoneSanatorium2";
                glukhar.BossZone = "ZoneSanatorium1,ZoneSanatorium2";
                if (svmconfig.Raids.RaidEvents.HealthResortIncludeGuards)
                {
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossTagilla", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossSanitar", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerSanitar", "2"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKojaniy", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerKojaniy", "2"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossBully", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "4"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(goons);
                    locs.Shoreline.Base.BossLocationSpawn.Add(kaban);
                    locs.Shoreline.Base.BossLocationSpawn.Add(kolontay);
                    locs.Shoreline.Base.BossLocationSpawn.Add(glukhar);
                }
                else
                {
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossTagilla", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossSanitar", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerSanitar", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKojaniy", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerKojaniy", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossBully", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerBully", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossBoar", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerKojaniy", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKolontay", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerSanitar", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossGluhar", 100, "ZoneSanatorium1,ZoneSanatorium2", "followerGluharSecurity", "0"));
                    locs.Shoreline.Base.BossLocationSpawn.Add(goons);
                }
            }
            if (svmconfig.Raids.RaidEvents.BossesOnCustoms)
            {
                locs.Bigmap.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKilla", 100, "ZoneOldAZS", "followerBully", "0"));
                locs.Bigmap.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossKojaniy", 100, "ZoneFactoryCenter", "followerKojaniy", "2"));
                locs.Bigmap.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossSanitar", 100, "ZoneGasStation", "followerSanitar", "2"));
                locs.Bigmap.Base.BossLocationSpawn.Add(CreateBasicBossWave("bossTagilla", 100, "ZoneOldAZS", "followerBully", "0"));
            }
                if (svmconfig.Raids.RaidEvents.CultistBosses)
            {
                foreach (var map in new[] { locs.Bigmap, locs.Shoreline, locs.Woods, locs.Lighthouse }) // Made by abominable intellegence, turns out my older version was referencing open zones instead of replacing them even after adding them into each map.
                {
                    var cultists = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Cultists"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                    cultists.BossZone = map.Base.OpenZones;
                    cultists.BossChance = svmconfig.Raids.RaidEvents.CultistBossesChance;
                    map.Base.BossLocationSpawn.Add(cultists);
                }
            }
            if (svmconfig.Raids.RaidEvents.GoonsFactory)
            {
                BossLocationSpawn goons = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Goons"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                goons.BossZone = "BotZone";
                goons.BossChance = svmconfig.Raids.RaidEvents.GoonsFactoryChance;
                locs.Factory4Day.Base.BossLocationSpawn.Add(goons);
                locs.Factory4Night.Base.BossLocationSpawn.Add(goons);
            }
            if (svmconfig.Raids.RaidEvents.GlukharLabs)
            {
                BossLocationSpawn glukhar = JsonSerializer.Deserialize<BossLocationSpawn>(loadName!["Glukhar"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                glukhar.BossZone = "BotZoneFloor1,BotZoneFloor2";
                locs.Laboratory.Base.BossLocationSpawn.Add(glukhar);
            }
            foreach (Location loc in locs.GetDictionary().Values)
            {
                foreach (var bosses in loc.Base.BossLocationSpawn)
                {
                    if (bosses.BossName == "arenaFighterEvent" && loc.Base.Id == "bigmap")
                    {
                        bosses.BossChance = svmconfig.Raids.RaidEvents.HoundsCustoms;
                    }
                    if (bosses.BossName == "arenaFighterEvent" && loc.Base.Id == "Woods")
                    {
                        bosses.BossChance = svmconfig.Raids.RaidEvents.HoundsWoods;
                    }
                    if (bosses.BossName == "peacemaker" && loc.Base.Id == "Shoreline")
                    {
                        bosses.BossChance = svmconfig.Raids.RaidEvents.PeaceFighters;
                    }
                    if (bosses.BossName == "skier" && loc.Base.Id == "bigmap")
                    {
                        bosses.BossChance = svmconfig.Raids.RaidEvents.SkierFighters;
                    }
                }
            }
        }
        public BossLocationSpawn CreateBasicBossWave(string bossname, double bosschance, string zones, string escorttype, string escortamount)
        {
            return new BossLocationSpawn
            {
                BossName = bossname,
                BossChance = bosschance,
                BossZone = zones,
                IsBossPlayer = false,
                BossDifficulty = "normal",
                BossEscortType = escorttype,
                BossEscortDifficulty = "normal",
                BossEscortAmount = escortamount,
                Time = -1
            };
        }
    }
}
