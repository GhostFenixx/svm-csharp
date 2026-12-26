using Greed.Models;
using HarmonyLib;
using SPTarkov.Common.Extensions;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils.Cloners;
using TraderID = SPTarkov.Server.Core.Models.Enums.Traders;

namespace ServerValueModifier.Sections
{
    internal class Services(ISptLogger<SVM> logger, GlobalTable globals,  ICloner _cloner, InsuranceConfig insurance, RepairConfig repair, TemplateTable templateTable, TradersTable traders, MainClass.MainConfig svmcfg)
    {
        public void ServicesSection()
        {
            var suits = templateTable.Customization;

            //Insurance section
            if (svmcfg.Services.EnableInsurance)
            {
                insurance.ReturnChancePercent[TraderID.THERAPIST] = svmcfg.Services.Therapist.ReturnChance;
                insurance.ReturnChancePercent[TraderID.PRAPOR] = svmcfg.Services.Prapor.ReturnChance;
                insurance.ReturnChancePercent[TraderID.JAEGER] = svmcfg.Services.Jaeger.ReturnChance;
                if (svmcfg.Services.Therapist.ReturnChance == 0 && svmcfg.Services.Prapor.ReturnChance == 0 && svmcfg.Services.Jaeger.ReturnChance == 0)//Convoluted system, if no traders with insurance enabled - game acts wonky,
                                                                                                                                                        //inserting default_trader object, which by interacting with you cause server to hang.
                                                                                                                                                        //Therefore, solution is either disable insurance on items or disable one trader (or the other)
                {
                    logger.Warning("[SVM] Insurance - both traders return chance are 0%, disabling insurance availability - it will affect other traders");
                    //var baseitem = templateTable.Items;
                    foreach (var item in templateTable.Items)
                    {
                        if (item.Value.Properties.ContainsJsonProperty("InsuranceDisabled"))
                        {
                            item.Value.Properties.InsuranceDisabled = true;
                        }
                    }
                }
                else
                {
                    if (svmcfg.Services.Therapist.ReturnChance == 0)
                    {
                        traders[TraderID.THERAPIST].Base.Insurance.Availability = false;
                    }
                    if (svmcfg.Services.Prapor.ReturnChance == 0)
                    {
                        traders[TraderID.PRAPOR].Base.Insurance.Availability = false;
                    }
                    if (svmcfg.Services.Jaeger.ReturnChance == 0)
                    {
                        traders[TraderID.JAEGER].Base.Insurance.Availability = false;
                    }
                }

                TraderInsurance? praporinsurance = traders[TraderID.PRAPOR].Base.Insurance;
                TraderInsurance? therapistinsurance = traders[TraderID.THERAPIST].Base.Insurance;
                TraderInsurance? jaegerinsurance = traders[TraderID.JAEGER].Base.Insurance;
                praporinsurance.MaxStorageTime = svmcfg.Services.Prapor.StorageTime;
                praporinsurance.MinReturnHour = svmcfg.Services.Prapor.ReturnTimeMin;
                praporinsurance.MaxReturnHour = svmcfg.Services.Prapor.ReturnTimeMax;
                therapistinsurance.MaxStorageTime = svmcfg.Services.Therapist.StorageTime;
                therapistinsurance.MinReturnHour = svmcfg.Services.Therapist.ReturnTimeMin;
                therapistinsurance.MaxReturnHour = svmcfg.Services.Therapist.ReturnTimeMax;
                jaegerinsurance.MaxStorageTime = svmcfg.Services.Jaeger.StorageTime;
                jaegerinsurance.MinReturnHour = svmcfg.Services.Jaeger.ReturnTimeMin;
                jaegerinsurance.MaxReturnHour = svmcfg.Services.Jaeger.ReturnTimeMax;

                insurance.ChanceNoAttachmentsTakenPercent = svmcfg.Services.InsuranceAttachmentChance;
                insurance.RunIntervalSeconds = svmcfg.Services.InsuranceInterval;
                double[] therapistlevels = [svmcfg.Services.Therapist.Lv1, svmcfg.Services.Therapist.Lv2, svmcfg.Services.Therapist.Lv3, svmcfg.Services.Therapist.Lv4];
                double[] praporlevels = [svmcfg.Services.Prapor.Lv1, svmcfg.Services.Prapor.Lv2, svmcfg.Services.Prapor.Lv3, svmcfg.Services.Prapor.Lv4];
                double[] jaegerlevels = [svmcfg.Services.Jaeger.Lv1, svmcfg.Services.Jaeger.Lv2, svmcfg.Services.Jaeger.Lv3, svmcfg.Services.Jaeger.Lv4];
                if (svmcfg.Services.EnableTimeOverride)
                {
                    insurance.ReturnTimeOverrideSeconds = svmcfg.Services.InsuranceTimeOverride;
                }
                int i = 0;
                foreach (var level in traders[TraderID.THERAPIST].Base.LoyaltyLevels)
                {
                    level.InsurancePriceCoefficient = therapistlevels[i];
                    i++;

                }
                i = 0;
                foreach (var level in traders[TraderID.PRAPOR].Base.LoyaltyLevels)
                {
                    level.InsurancePriceCoefficient = praporlevels[i];
                    i++;
                }
                i = 0;
                foreach (var level in traders[TraderID.JAEGER].Base.LoyaltyLevels)
                {
                    level.InsurancePriceCoefficient = jaegerlevels[i];
                    i++;
                }
            }

            //Clothing section
            if (svmcfg.Services.ClothesAnySide)
            {
                globals.Configuration.Customization.ProfileVersionsBothFactionsSuitsInterface = globals.Configuration.PdtSettings.OperatorEligibleEditions; //Lazy shortcut, this field has all editions

                foreach (var suit in suits)
                {
                    if (suit.Value.Parent == "5cd944ca1388ce03a44dc2a4" || suit.Value.Parent == "5cd944d01388ce000a659df9" || suit.Value.Parent == "5cc0868e14c02e000c6bea68" || suit.Value.Parent == "5cc0869814c02e000a4cad94") //suit.Value.Parent == "5cc0868e14c02e000c6bea68"
                    {
                        suit.Value.Properties.AvailableAsDefault = true;
                        suit.Value.Properties.ProfileVersions = [];
                        suit.Value.Properties.ProfileVersionsIgnoresSide = globals.Configuration.PdtSettings.OperatorEligibleEditions;
                        suit.Value.Properties.Game = ["regular"];
                        if (suit.Value.Properties.Side is not null) 
                        {
                            if (suit.Value.Properties.Side.Contains("Savage") && svmcfg.Services.ScavClothes)//Second thing is redundant, but in case i'd want to split battlepass and scav clothing - it would save me one edit in this section.
                            {
                                suit.Value.Properties.Side = ["Bear", "Usec", "Savage"];
                            }
                            else
                            {
                               suit.Value.Properties.Side = ["Bear", "Usec"];//5.0 useless atm, because another faction clothing will be completely missing even with 'IgnoresSide' and other doodads, so we just enforce it old fashioned way until fixed.
                            }
                        }
                    }
                //        suit.Value.Properties.Game = ["eft"];
                //        suit.Value.Properties.Side = ["Bear", "Usec", "Savage"];
                }
            }

            if (svmcfg.Services.ClothesFree || svmcfg.Services.ClothesLevelUnlock)
            {
                foreach (var suit in traders[TraderID.RAGMAN].Suits)
                {
                    if (svmcfg.Services.ClothesLevelUnlock)
                    {
                        suit.IsHiddenInPVE = false;
                        if (suit.Requirements == null) continue;
                        suit.Requirements.LoyaltyLevel = 1;
                        suit.Requirements.ProfileLevel = 1;
                        suit.Requirements.Standing = 0;
                        suit.Requirements.PrestigeLevel = 0;
                        suit.Requirements.QuestRequirements = [];
                        suit.Requirements.AchievementRequirements = [];
                        //suit.Requirements.RequiredTid = new MongoId("");
                    }
                    if (svmcfg.Services.ClothesFree)
                    {
                        suit.Requirements.ItemRequirements = [];
                    }
                }
            }
            //Health Markup Section
            if (svmcfg.Services.EnableHealMarkup)
            {
                globals.Configuration.Health.HealPrice.TrialRaids = svmcfg.Services.FreeHealRaids;
                globals.Configuration.Health.HealPrice.TrialLevels = svmcfg.Services.FreeHealLvl;
                double[] therapistheallevels = [svmcfg.Services.TherapistLvl1, svmcfg.Services.TherapistLvl2, svmcfg.Services.TherapistLvl3, svmcfg.Services.TherapistLvl4];
                int i = 0;
                foreach (var level in traders[TraderID.THERAPIST].Base.LoyaltyLevels)
                {
                    level.HealPriceCoefficient = 100 * therapistheallevels[i];
                    i++;
                }
            }
            //Repair Section
            if (svmcfg.Services.EnableRepair)
            {
                repair.ArmorKitSkillPointGainPerRepairPointMultiplier = svmcfg.Services.RepairBox.ArmorSkillMult;
                repair.WeaponTreatment.PointGainMultiplier = svmcfg.Services.RepairBox.WeaponMaintenanceSkillMult;
                repair.RepairKitIntellectGainMultiplier.Weapon = svmcfg.Services.RepairBox.IntellectSkillMultWeaponKit;
                repair.RepairKitIntellectGainMultiplier.Armor = svmcfg.Services.RepairBox.IntellectSkillMultArmorKit;
                repair.ApplyRandomizeDurabilityLoss = !svmcfg.Services.RepairBox.NoRandomRepair;
                foreach (var trader in traders)
                {
                    if (trader.Key == TraderID.SKIER || trader.Key == TraderID.PRAPOR || trader.Key == TraderID.MECHANIC) //5a7c2eca46aef81a7ca2145d
                    {
                        int i = 0;
                        foreach (var level in traders[trader.Key].Base.LoyaltyLevels)
                        {
                            level.RepairPriceCoefficient *= svmcfg.Services.RepairBox.RepairMult;
                            i++;
                        }
                    }
                }
                if (svmcfg.Services.RepairBox.OpArmorRepair)
                {
                    foreach (var armor in globals.Configuration.ArmorMaterials)
                    {
                        armor.Value.MaxRepairDegradation = 0;
                        armor.Value.MinRepairDegradation = 0;
                        armor.Value.MaxRepairKitDegradation = 0;
                        armor.Value.MinRepairKitDegradation = 0;
                    }
                }
                if (svmcfg.Services.RepairBox.OpGunRepair)
                {
                    Dictionary<MongoId, TemplateItem> items = templateTable.Items;
                    foreach (TemplateItem basetemplate in items.Values)
                    {
                        if (basetemplate.Properties.MaxRepairDegradation is not null && basetemplate.Properties.MaxRepairKitDegradation is not null)
                        {
                            basetemplate.Properties.MinRepairDegradation = 0;
                            basetemplate.Properties.MaxRepairDegradation = 0;
                            basetemplate.Properties.MinRepairKitDegradation = 0;
                            basetemplate.Properties.MaxRepairKitDegradation = 0;
                        }
                    }
                }
            }
        }
    }
}