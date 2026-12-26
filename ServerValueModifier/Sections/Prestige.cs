using Greed.Models;
using Greed.Models.HideoutData;
using HarmonyLib;
using ServerValueModifier;
using SPTarkov.Common.Extensions;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Helpers.Bot;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables.Globals;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;
using SPTarkov.Server.Core.Utils.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using static ServerValueModifier.SVM;

namespace ServerValueModifier.Sections
{
    internal class Prestige(ISptLogger<SVM> logger, TemplateTable templateTable, ModHelper modHelper, ICloner _cloner, MainClass.MainConfig svmconfig)
    {
        //int center = type 11
        // nutrition unit = type 8
        // rest space = 9
        // security = 1
        public void PrestigeSection()
        {

            PrestigeLevel[] levels = [svmconfig.Prestige.FirstPrestige, svmconfig.Prestige.SecondPrestige, svmconfig.Prestige.ThirdPrestige, svmconfig.Prestige.FourthPrestige, svmconfig.Prestige.FifthPrestige, svmconfig.Prestige.SixthPrestige];
            SPTarkov.Server.Core.Models.Eft.Common.Tables.Prestige prestige = templateTable.Prestige;
            int i = 0;
            foreach (var level in levels)
            {
                if (level.Enable)
                {
                    //PrestigeLoop(level, prestige, i); //I've run out of logical names for methods, heh.
                    PrestigeTransferEdit(prestige.Elements[i].TransferConfigs, level.Height, level.Skills, level.Mastery, level.Filter);
                    PrestigeSetup(level, prestige.Elements[i]);
                }
                i++;
            }
        }
        public void PrestigeSetup(PrestigeLevel level, PrestigeElement? elem)
        {

            string wavesfile = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            JsonNode loadName = JsonNode.Parse(File.ReadAllText(System.IO.Path.Combine(wavesfile, "Misc", "PrestigeData.json")));
            int index = 0;
            PrestigeElement Rewriter = new();
            Rewriter = _cloner.Clone(elem);
            Rewriter.Conditions.Clear();
            if (level.Level != 0)
            {
               QuestCondition cond = JsonSerializer.Deserialize <QuestCondition>(loadName!["Level"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.Value = level.Level;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.Currency != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Item"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                var rub = JsonSerializer.Deserialize<ListOrT<string>>(loadName!["Roubles"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                var euro = JsonSerializer.Deserialize<ListOrT<string>>(loadName!["Euros"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                var dollars = JsonSerializer.Deserialize<ListOrT<string>>(loadName!["Dollars"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.Value = level.Currency;
                switch(level.CurrencyType)
                {
                    case 0:
                        cond.Target = rub; break;
                    case 1:
                        cond.Target = dollars; break;
                    case 2:
                        cond.Target = euro; break;
                }
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.Strength != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Strength"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.Value = level.Strength;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.Charisma != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Charisma"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Value = level.Charisma;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.Endurance != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Endurance"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Value = level.Endurance;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.IntelligenceCenter != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Hideout"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.AreaType = (HideoutAreas?)11;
                cond.Value = level.IntelligenceCenter;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.Security != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Hideout"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.AreaType = (HideoutAreas?)1;
                cond.Value = level.Security;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.RestSpace != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Hideout"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.AreaType = (HideoutAreas?)9;
                cond.Value = level.RestSpace;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            if (level.NutritionUnit != 0)
            {
                QuestCondition cond = JsonSerializer.Deserialize<QuestCondition>(loadName!["Hideout"]!.ToString(), JsonUtil.JsonSerializerOptionsIndented)!;
                cond.AreaType = (HideoutAreas?)8;
                cond.Value = level.NutritionUnit;
                cond.Id = new MongoId();
                cond.Index = index;
                cond.Properties.Index = index;
                Rewriter.Conditions.Add(cond);
                index++;
            }
            foreach (var condition in elem.Conditions) //Partially using old method for now, because handling different quest IDs for each level type is a mess
            {
                if (condition.Target is not null) // Nullcheck, duh, otherwise exception on paranthesis.
                {
                    if (level.Collector && condition.Target.Item == "5c51aac186f77432ea65c552")
                    {
                        condition.Index = index;
                        condition.Properties.Index = index;
                        Rewriter.Conditions.Add(condition);
                        index++;
                    }
                    if (level.NewBeginning && ( condition.Target.Item == "6aad73ddedf6e9696e0f60d4" || condition.Target.Item == "6aad73e67a336545ed0657f3" || condition.Target.Item == "6aad74057a336545ed065807" || condition.Target.Item == "6aad740f5e7f204c2d088f42" || condition.Target.Item == "6aad741ff8ee02b31009ca11"))
                    {
                        condition.Index = index;
                        condition.Properties.Index = index;
                        Rewriter.Conditions.Add(condition);
                        index++;
                    }
                    if (level.StoryQuests && (condition.Target.Item == "68da33fe00868edcb6025ac4" || condition.Target.Item == "68cbd33676fe74b1e80bfd91" || condition.Target.Item == "6903d779fdfc4078740a4bd0" || condition.Target.Item == "68e2ecfeb88d405a420774f5"))
                    {
                        condition.Index = index;
                        condition.Properties.Index = index;
                        Rewriter.Conditions.Add(condition);
                        index++;
                    }
                }
            }
			elem.Conditions = Rewriter.Conditions;

        }
        public void PrestigeTransferEdit(TransferConfigs edit, int height, int skills, int mastery, bool filter)
        {
            edit.StashConfig.YCellCount = height;
            edit.SkillConfig.TransferMultiplier = 1 - ((double)skills / 100 );
            edit.MasteringConfig.TransferMultiplier = 1 - ((double)mastery / 100 );
            if (filter)
            {
                edit.StashConfig.Filters.IncludedItems = ["54009119af1c881c07000029"];
            }
        }
    }
}
