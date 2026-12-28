using Greed.Models;
using SPTarkov.Common.Extensions;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;
using System.Reflection;

namespace ServerValueModifier.Sections
{
    internal class Bots(ISptLogger<SVM> logger, LocationTable locs, BotConfig bots, BotTable botTable, MainClass.MainConfig svmconfig)
    {
        public void BotsSection()
        {

            if (svmconfig.Bots.EqualHealth)
            {
                foreach (var bottype in botTable.Types)
                {
                    if (bottype.Value.BotHealth.BodyParts is not null && bottype.Key != "ravangezryachiyevent" && !bottype.Key.Contains("infected")) // Excluded some event based AI
                    {
                        foreach (var bodypart in bottype.Value.BotHealth.BodyParts) // cycles thru multiple health options if any AI has more than one (turns out by default - none)
                        {
                            EqualizeHealth(bodypart, "Max");
                            EqualizeHealth(bodypart, "Min");
                        }
                    }
                }
            }
            //Disables goons map rotation if true.
            bots.GoonSpawnSystem.Enabled = !svmconfig.Bots.AIChance.ForceGoons;
            //Double cycle to go through every location and every boss wave,
            //using switch to sort through boss names to adjust their spawn chances accordingly
            foreach (var loc in locs.GetDictionary().Values)
            {
                if (loc.Base.Name != "terminal") // 2.3.1 - we ignore Terminal entries to avoid any issues there.
                {
                    foreach (var chances in loc.Base.BossLocationSpawn)
                    {
                        switch (chances.BossName)
                        {
                            case "bossBoar":
                                chances.BossChance = svmconfig.Bots.AIChance.Kaban;
                                break;
                            case "bossKolontay":
                                if (loc.Base.Id == "Sandbox_high")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.KolontayGZ;
                                }
                                if (loc.Base.Id == "TarkovStreets")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.KolontayStreets;
                                }
                                break;
                            case "bossPartisan":
                                if (loc.Base.Id == "bigmap")//Need to do switch here at this point, TODO
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.PartisanCustoms;
                                    if (svmconfig.Bots.AIChance.ForcePartisan) //Partisan has some quirky triggers i can't really work with,
                                                                               //therefore - removing it for boss to spawn just like any other - via chance
                                                                               //Could be nice to rework it to check it once, maybe method? TODO
                                    {
                                        chances.TriggerId = "";
                                        chances.TriggerName = "";
                                    }
                                }
                                if (loc.Base.Id == "Shoreline")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.PartisanShoreline;
                                    if (svmconfig.Bots.AIChance.ForcePartisan)
                                    {
                                        chances.TriggerId = "";
                                        chances.TriggerName = "";
                                    }
                                }
                                if (loc.Base.Id == "Lighthouse")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.PartisanLighthouse;
                                    if (svmconfig.Bots.AIChance.ForcePartisan)
                                    {
                                        chances.TriggerId = "";
                                        chances.TriggerName = "";
                                    }
                                }
                                if (loc.Base.Id == "Woods")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.PartisanWoods;
                                    if (svmconfig.Bots.AIChance.ForcePartisan)
                                    {
                                        chances.TriggerId = "";
                                        chances.TriggerName = "";
                                    }
                                }
                                break;
                            case "bossBully":
                                chances.BossChance = svmconfig.Bots.AIChance.Reshala;
                                break;
                            case "bossSanitar":
                                chances.BossChance = svmconfig.Bots.AIChance.Sanitar;
                                break;
                            case "bossKilla":
                                chances.BossChance = svmconfig.Bots.AIChance.Killa;
                                break;
                            case "bossTagilla":
                                if (loc.Base.Id == "factory4_night")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.TagillaNight;
                                }
                                if (loc.Base.Id == "factory4_day")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.Tagilla;
                                }
                                if (loc.Base.Id == "Interchange")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.TagillaInterchange;
                                }
                                break;
                            case "bossGluhar":
                                if (loc.Base.Id == "RezervBase")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.Glukhar;
                                }
                                //if (loc.Base.Id == "Lighthouse") // Need to find out first if that's even active with latest lighthouse.
                                //{
                                //    chances.BossChance = svmconfig.Bots.AIChance.LighthouseGlukhar;
                                //}
                                break;
                            case "bossKojaniy":
                                chances.BossChance = svmconfig.Bots.AIChance.Shturman;
                                break;
                            case "bossZryachiy":
                                chances.BossChance = svmconfig.Bots.AIChance.Zryachiy;
                                break;
                            case "exUsecFree":
                                chances.BossChance = svmconfig.Bots.AIChance.Rogue;
                                break;
                            case "bossKnight":
                                if (loc.Base.Id == "bigmap")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.Trio;
                                    bots.GoonSpawnSystem.SpawnChance = svmconfig.Bots.AIChance.Trio;
                                }
                                if (loc.Base.Id == "Shoreline")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.TrioShoreline;
                                }
                                if (loc.Base.Id == "Lighthouse")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.TrioLighthouse;
                                }
                                if (loc.Base.Id == "Woods")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.TrioWoods;
                                }
                                break;
                            case "pmcBot":
                                if (loc.Base.Id == "laboratory")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.RaiderLab;
                                }
                                if (loc.Base.Id == "RezervBase")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.RaiderReserve;
                                }
                                break;
                            case "sectantPriest":
                                if (loc.Base.Id == "factory4_night")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.CultistFactory;
                                }
                                if (loc.Base.Id == "Woods")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.CultistWoods;
                                }
                                if (loc.Base.Id == "bigmap")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.CultistCustoms;
                                }
                                if (loc.Base.Id == "Shoreline")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.CultistShoreline;
                                }
                                if (loc.Base.Id == "Sandbox_high")
                                {
                                    chances.BossChance = svmconfig.Bots.AIChance.CultistGroundZero;
                                }
                                break;
                        }
                    }
                }
            }
            //bots.Durability.BotDurabilities
            //bots.Durability.BotDurabilities["assault"].Weapon
            //Separated in a different property.
            bots.Durability.Pmc.Armor.MinDelta = 100 - svmconfig.Bots.PMC.ArmorMin;
            bots.Durability.Pmc.Armor.MaxDelta = 100 - svmconfig.Bots.PMC.ArmorMax;
            bots.Durability.Pmc.Weapon.LowestMax = svmconfig.Bots.PMC.WeaponMin;
            bots.Durability.Pmc.Weapon.HighestMax = svmconfig.Bots.PMC.WeaponMax;
            foreach (var bottype in bots.Durability.BotDurabilities.Keys)
            {
                switch (bottype)
                {
                    case "assault" or "crazyassaultevent" or "cursedassault":
                        AdjustDurab(bots, bottype, svmconfig.Bots.SCAV);
                        break;
                    case "boss" or "sectantpriest" or "sectantpredvestnik" or "sectantprizrak" or "sectantoni":
                        AdjustDurab(bots, bottype, svmconfig.Bots.Boss);
                        break;
                    case "pmcbot" or "arenafighterevent" or "arenafighter":
                        AdjustDurab(bots, bottype, svmconfig.Bots.Raider);
                        break;
                    case "follower" or "sectantwarrior":
                        AdjustDurab(bots, bottype, svmconfig.Bots.Follower);
                        break;
                    case "exusec":
                        AdjustDurab(bots, bottype, svmconfig.Bots.Rogue);
                        break;
                    case "marksman":
                        AdjustDurab(bots, bottype, svmconfig.Bots.Marksman);
                        break;
                }
            }

        }
        public void EqualizeHealth(BodyPart body, string minmax)
        {
            PropertyInfo? value = typeof(MinMax<double>).GetProperty(minmax);
            value.SetValue(body.Head, 35);
            value.SetValue(body.Chest, 85);
            value.SetValue(body.Stomach, 70);
            value.SetValue(body.LeftArm, 60);
            value.SetValue(body.RightArm, 60);
            value.SetValue(body.LeftLeg, 65);
            value.SetValue(body.RightLeg, 65);
        }
        public void AdjustDurab(BotConfig bots, string bottype, Greed.Models.AI.BotDurability type)
        {
            logger.Success(bottype + " " + bots.Durability.BotDurabilities[bottype].Weapon.HighestMax + " " + bots.Durability.BotDurabilities[bottype].Weapon.LowestMax + " " + bots.Durability.BotDurabilities[bottype].Armor.MinDelta + " " + bots.Durability.BotDurabilities[bottype].Armor.MaxDelta);
            bots.Durability.BotDurabilities[bottype].Weapon.HighestMax = Math.Clamp(type.WeaponMax, 0, 100); //Shitty bandaid - TODO proper clamp throughout whole app on fields that may affect each other(but not limited to), like minimum and maximums
           bots.Durability.BotDurabilities[bottype].Weapon.LowestMax = Math.Clamp(type.WeaponMin, 0, 100);
           bots.Durability.BotDurabilities[bottype].Armor.MinDelta = Math.Clamp(100 - type.ArmorMax, 0, 100);
           bots.Durability.BotDurabilities[bottype].Armor.MaxDelta = Math.Clamp(100 - type.ArmorMin, 0, 100);
            logger.Warning(bottype + " " + bots.Durability.BotDurabilities[bottype].Weapon.HighestMax + " " + bots.Durability.BotDurabilities[bottype].Weapon.LowestMax+ " " + bots.Durability.BotDurabilities[bottype].Armor.MinDelta + " " + bots.Durability.BotDurabilities[bottype].Armor.MaxDelta);
        }

    }
}
