using Greed.Models;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Constants;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;

namespace ServerValueModifier.Sections
{
    internal class PMC(ISptLogger<SVM> logger, TemplateTable templateTable, PmcConfig pmc, BotConfig bot, BotTable bottypes, LocationTable locs, MainClass.MainConfig svmcfg)
    {
        public void PMCSection()
        {
            var items = templateTable.Items;
            pmc.IsUsec = svmcfg.PMC.PMCRatio;
            pmc.BotRelativeLevelDelta.Min = svmcfg.PMC.LevelDownMargin;
            pmc.BotRelativeLevelDelta.Max = svmcfg.PMC.LevelUpMargin;

            if (svmcfg.PMC.ChancesEnable)
            {
                pmc.HostilitySettings[Roles.PmcBear].UsecEnemyChance = svmcfg.PMC.PMCChance.HostilePMC;
                pmc.HostilitySettings[Roles.PmcUsec].UsecEnemyChance = svmcfg.PMC.PMCChance.HostileSamePMC;
                pmc.HostilitySettings[Roles.PmcBear].BearEnemyChance = svmcfg.PMC.PMCChance.HostileSamePMC;
                pmc.HostilitySettings[Roles.PmcUsec].BearEnemyChance = svmcfg.PMC.PMCChance.HostilePMC;//hehe, palindromes
                string[] applicabletypes = [Roles.PmcBear, Roles.PmcUsec];
                for (int i = 0 ; i < applicabletypes.Length; i++)
                {
                    foreach (var item in bottypes.Types[applicabletypes[i]].BotDifficulty)
                    {
                        item.Value.Mind.DefaultBearBehaviour = SPTarkov.Server.Core.Models.Eft.Bot.GlobalSettings.BotGlobalsMindSettings.EWarnBehaviour.ChancedEnemies;
                        item.Value.Mind.DefaultUsecBehaviour = SPTarkov.Server.Core.Models.Eft.Bot.GlobalSettings.BotGlobalsMindSettings.EWarnBehaviour.ChancedEnemies;
                    }
                }
                pmc.LooseWeaponInBackpackChancePercent = svmcfg.PMC.PMCChance.PMCLooseWep;
                pmc.WeaponHasEnhancementChancePercent = svmcfg.PMC.PMCChance.PMCWepEnhance;

                //pmc.AddPrefixToSameNamePMCAsPlayerChance = svmcfg.PMC.PMCChance.PMCNamePrefix; TODO
                pmc.AllPMCsHavePlayerNameWithRandomPrefixChance = svmcfg.PMC.PMCChance.PMCAllNamePrefix;
            }

            if (svmcfg.PMC.LootableMelee)//Honestly it should migrate to Items  
            {
                foreach (TemplateItem basetemplate in items.Values)
                {
                    if (basetemplate.Parent == "5447e1d04bdc2dff2f8b4567" && basetemplate.Id != "6087e570b998180e9f76dc24")
                    {
                        basetemplate.Properties.UnlootableFromSide = [];
                    }
                }
            }



            if (svmcfg.PMC.DisableLowLevelPMC)
            {
                try
                {
                    //bot.Equipment["pmc"].Randomisation[0].LevelRange.Min = 1;
                    //bot.Equipment["pmc"].Randomisation[0].LevelRange.Max = 14;//svm.cfg.PMC.LvlRange1
                    //bot.Equipment["pmc"].Randomisation[1].LevelRange.Min = 15;// svm.cfg.PMC.LvlRange1 + 1
                    //bot.Equipment["pmc"].Randomisation[1].LevelRange.Max = 22;//svm.cfg.PMC.LvlRange2
                    //bot.Equipment["pmc"].Randomisation[2].LevelRange.Min = 23;// svm.cfg.PMC.LvlRange2 + 1
                    //bot.Equipment["pmc"].Randomisation[2].LevelRange.Max = 45;//svm.cfg.PMC.LvlRange3 
                    //bot.Equipment["pmc"].Randomisation[2].LevelRange.Min = 46;// svm.cfg.PMC.LvlRange3 + 1
                    //No point declaring Max of Level range 4 since it goes to 100, gotta limit level ranges to 75 to avoid hitting the ceiling.
                    //So they won't overlap this way, 3 fields for user control and being catched if certain mods deletes them.

                    //REWORKED
                    //Never ended as i wanted it to be, instead - i will just remove first 2 random levels and adjust last 2 to balance it out.
                    bot.Equipment["pmc"].Randomisation.RemoveRange(0, 1);
                    bot.Equipment["pmc"].Randomisation[0].LevelRange.Max = 29;
                    bot.Equipment["pmc"].Randomisation[0].LevelRange.Min = 1;
                    bot.Equipment["pmc"].Randomisation[1].LevelRange.Max = 99;
                    bot.Equipment["pmc"].Randomisation[1].LevelRange.Min = 30;

                }
                catch
                {
                    logger.Warning("[SVM] AI PMC - Level Ranges missing, probably another mod in action that reworks them, ignoring changes");
                }
            }
            //bot.Equipment["pmc"].Randomisation[1].LevelRange.Min = 1; According to Acid - they shouldn't overlap, therefore i'll just remove first level range and leave it be.
            //bot.Equipment["pmc"].Randomisation[2].LevelRange.Min = 1; Probably will just allow user to adjust every range eventually.
            //bot.Equipment["pmc"].Randomisation[3].LevelRange.Min = 1;

            if (svmcfg.PMC.NameOverride && svmcfg.PMC.NamesEnable)
            {
                List<string> names = svmcfg.PMC.PMCNameList.Split("\r\n").ToList();
                    bottypes.Types[Roles.PmcBear].FirstNames = names;
                    //bottypes.Types["usec"].FirstNames = names;
                    bottypes.Types[Roles.PmcUsec].FirstNames = names;
                    //bottypes.Types["bear"].FirstNames = names;
            }
            else if (svmcfg.PMC.NamesEnable)
            {
                string[] names = svmcfg.PMC.PMCNameList.Split("\r\n");
                foreach (string name in names)
                {
                    bottypes.Types[Roles.PmcBear].FirstNames.Add(name);
                    //bottypes.Types["usec"].FirstNames.Add(name);
                    bottypes.Types[Roles.PmcUsec].FirstNames.Add(name);
                    //bottypes.Types["bear"].FirstNames.Add(name);
                }

            }
        }
    }
}
