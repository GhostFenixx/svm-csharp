using Greed.Models;
using HarmonyLib;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Constants;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services;
using SPTarkov.Server.Core.Utils.Cloners;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace ServerValueModifier.Sections
{
    //Threw it at Claude to refactor it, since it's one of the method-heavy sections, apparently had so me extreme case-errors it fixed, neat.
    internal class Advanced(ISptLogger<SVM> logger, TemplateTable templateTable, CoreConfig coreConfig, PmcChatResponseConfig chatConfig, RagfairConfig fleaconfig, TraderConfig traderConfig, TradersTable traders, GlobalTable globalConfig, MainClass.MainConfig svmconfig, ICloner _cloner)
    {
        private static readonly Dictionary<string, string> TraderIds = new()
        {
            ["Therapist"] = "54cb57776803fa99248b456e",
            ["Prapor"] = "54cb50c76803fa8b248b4571",
            ["Mechanic"] = "5a7c2eca46aef81a7ca2145d",
            ["Ragman"] = "5ac3b934156ae10c4430e83c",
            ["Jaeger"] = "5c0647fdd443bc2504c2d371",
            ["Peacekeeper"] = "5935c25fb3acc3127c3d8cd9",
            ["Ref"] = "6617beeaa9cfa777ca915b7c",
            ["Skier"] = "58330581ace78e27b8b10cee",
        };

        public void ItemChangerSection()
        {
            ApplyMailSettings();
            ApplyFleaMultipliers();
            ApplyFenceBlacklist();
            ApplyCustomProperties();
            ApplyTraderAssort();
        }

        // Trimmed, non-empty, non-comment lines. Handles both \n and \r\n.
        private static IEnumerable<string> ConfigLines(string? text) =>
            (text ?? "")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => !line.StartsWith('#') && !line.StartsWith("//"));

        private static double ParseDouble(string value) =>
            Convert.ToDouble(value, CultureInfo.InvariantCulture);

        private void ApplyMailSettings()
        {
            // Set individually so other mods (e.g. Fika) can override these fields
            if (svmconfig.Custom.DisableCommando)
                coreConfig.Features.ChatbotFeatures.EnabledBots["6723fd51c5924c57ce0ca01e"] = false;

            if (svmconfig.Custom.DisableSPTFriend)
                coreConfig.Features.ChatbotFeatures.EnabledBots["6723fd51c5924c57ce0ca01f"] = false;

            if (svmconfig.Custom.DisablePMCMessages)
            {
                chatConfig.Victim.ResponseChancePercent = 0;
                chatConfig.Killer.ResponseChancePercent = 0;
            }
        }

        private void ApplyFleaMultipliers()
        {
            if ((svmconfig.Custom.FleaMultID?.Length ?? 0) <= 1) return;

            fleaconfig.Dynamic.GenerateBaseFleaPrices.ItemTplMultiplierOverride = [];
            foreach (string line in ConfigLines(svmconfig.Custom.FleaMultID).Where(l => l.Contains(':')))
            {
                try
                {
                    string[] parts = line.Split(':');
                    fleaconfig.Dynamic.GenerateBaseFleaPrices.ItemTplMultiplierOverride.Add(
                        parts[0], ParseDouble(parts[1].Replace(',', '.')));
                }
                catch (Exception ex)
                {
                    logger.Error($"[SVM] Advanced Features - Flea Market - Item's multipliers: bad line '{line}'\n{ex}");
                }
            }
        }

        private void ApplyFenceBlacklist()
        {
            foreach (string line in ConfigLines(svmconfig.Custom.Blacklist).Where(l => l.Length > 1))
                traderConfig.Fence.Blacklist.Add(line);
        }

        private void ApplyCustomProperties()
        {
            if (!svmconfig.Custom.IDChanger) return;

            logger.Info("[SVM] Custom Properties is loading");
            // Parent edits go first, so single items can be adjusted after en-masse changes
            ApplyParentEdits();
            ApplyItemEdits();
            ApplyGlobalEdits();
            ApplyHandbookPrices();
            logger.Success("[SVM] Custom properties successfully loaded");
        }

        private void ApplyParentEdits()
        {
            Dictionary<MongoId, TemplateItem> items = templateTable.Items;
            // Safe to build once: IIC only edits Properties, never Parent
            var byParent = items.Values.ToLookup(item => item.Parent.ToString());

            foreach (string line in ConfigLines(svmconfig.Custom.IDParent).Where(l => l.Contains(':')))
            {
                string[] variables = line.Split(':');
                Fixfields(variables, 1); // leave the ID as typed
                logger.Info("[SVM] Parent IIC: " + line);
                logger.Debug("[SVM] Affected by parent: ");
                foreach (var item in byParent[variables[0]])
                {
                    logger.Debug(item.Name.ToString());
                    variables[0] = item.Id.ToString();
                    IDChanger(variables, items);
                }
            }
        }

        private void ApplyItemEdits()
        {
            foreach (string line in ConfigLines(svmconfig.Custom.IDDefault).Where(l => l.Contains(':')))
            {
                string[] variables = line.Split(':');
                Fixfields(variables, 1); // leave the ID as typed
                logger.Info("[SVM] Default IIC: " + line);
                IDChanger(variables, templateTable.Items);
            }
        }

        private void ApplyGlobalEdits()
        {
            foreach (string line in ConfigLines(svmconfig.Custom.GlobalEditor).Where(l => l.Contains(':')))
            {
                string[] variables = line.Split(':');
                Fixfields(variables);
                logger.Info("[SVM] Global Editor: " + line);
                GlobalChanger(variables, globalConfig.Configuration);
            }
        }

        private void ApplyHandbookPrices()
        {
            var handbook = templateTable.Handbook.Items.ToLookup(item => item.Id.ToString());

            foreach (string line in ConfigLines(svmconfig.Custom.IDPrice))
            {
                try
                {
                    logger.Info("[SVM] Handbook Price: " + line);
                    string[] parts = line.Split(':');
                    double value = ParseDouble(parts[2]);

                    if (!handbook.Contains(parts[0]))
                        logger.Warning("[SVM] Handbook Price: ID not found: " + parts[0]);

                    foreach (var item in handbook[parts[0]])
                    {
                        item.Price = parts[1] switch
                        {
                            "+" => item.Price + value,
                            "-" => item.Price - value,
                            "*" => item.Price * value,
                            "/" => item.Price / value,
                            "=" => value,
                            _ => throw new NotSupportedException($"Operand '{parts[1]}' not supported")
                        };
                    }
                }
                catch (Exception ex)
                {
                    logger.Error($"[SVM] Advanced Features - Handbook price: bad line '{line}'\n{ex}");
                }
            }
        }

        private void ApplyTraderAssort()
        {
            foreach (string line in ConfigLines(svmconfig.Custom.AddTraderAssort).Where(l => l.Contains(':')))
            {
                try
                {
                    string[] parts = line.Split(':');
                    string traderId = TraderIds.GetValueOrDefault(parts[0], parts[0]);

                    switch (parts[1])
                    {
                        case "CLEAR":
                            ClearAssort(traderId);
                            break;
                        case "REMOVE":
                            RemoveOffers(traderId, parts[2]);
                            break;
                        default:
                            AddOffer(traderId, parts);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    logger.Error($"[SVM] Advanced Features - Add trader assort: bad line '{line}'\n{ex}");
                }
            }
        }

        private void ClearAssort(string traderId)
        {
            var assort = traders[traderId].Assort;
            assort.Items.Clear();
            assort.BarterScheme.Clear();
            assort.LoyalLevelItems.Clear();
        }

        private void RemoveOffers(string traderId, string tpl)
        {
            var assort = traders[traderId].Assort;
            var removed = assort.Items
                .Where(item => item.Template == tpl)
                .Select(item => item.Id.ToString())
                .ToHashSet();

            if (removed.Count == 0)
            {
                logger.Warning($"[SVM] REMOVE: No offers fitting the ID: {tpl} were found on trader: {traderId}. User error?");
                return;
            }

            // Collect children, grandchildren and so on
            bool added;
            do
            {
                added = false;
                foreach (var item in assort.Items)
                {
                    if (item.ParentId != null && removed.Contains(item.ParentId) && removed.Add(item.Id.ToString()))
                        added = true;
                }
            } while (added);

            foreach (var item in assort.Items.Where(i => removed.Contains(i.Id.ToString())))
            {
                assort.BarterScheme.Remove(item.Id);
                assort.LoyalLevelItems.Remove(item.Id);
            }
            assort.Items.RemoveAll(item => removed.Contains(item.Id.ToString()));
        }

        // Format: Trader:Currency:Count:ItemTpl:LoyaltyLevel
        // Everything is parsed and built before the trader is touched.
        private void AddOffer(string traderId, string[] parts)
        {
            if (parts.Length < 5)
                throw new FormatException("Expected Trader:Currency:Count:ItemID:LoyaltyLevel");

            var assort = traders[traderId].Assort;
            string tpl = parts[3];
            var template = templateTable.Items[tpl];
            int loyaltyLevel = Convert.ToInt32(parts[4], CultureInfo.InvariantCulture);

            string[] currencies = parts[1].Trim('[', ']').Split(',', StringSplitOptions.TrimEntries);
            string[] counts = parts[2].Trim('[', ']').Split(',', StringSplitOptions.TrimEntries);
            if (currencies.Length != counts.Length)
                throw new FormatException("Barter items and counts differ in length.");

            List<List<BarterScheme>> barterScheme = new()
            {
                currencies.Select((currency, i) => AddAssortBarter(currency, counts[i])).ToList()
            };

            Item item = AddAssortItem(tpl);
            List<Item> newItems = new() { item };
            AddChildItems(item, template, newItems);

            assort.Items.AddRange(newItems);
            assort.BarterScheme.Add(item.Id, barterScheme);
            assort.LoyalLevelItems.Add(item.Id, loyaltyLevel);
        }

        // Integrated armor plates and ammo pack contents
        private static void AddChildItems(Item parent, TemplateItem template, List<Item> output)
        {
            if (template.Properties.Slots != null && (template.Parent == "5448e54d4bdc2dcc718b4568" || template.Parent == "5448e5284bdc2dcb718b4567"))
            {
                foreach (var slot in template.Properties.Slots)
                {
                    if (slot.Name != "Left_side_plate" && slot.Name != "Right_side_plate" && slot.Name != "Front_plate" && slot.Name != "Back_plate" && slot.Properties.Filters.First().Plate.Value != "")
                    {
                        output.Add(new Item
                        {
                            Id = new MongoId(),
                            Template = slot.Properties.Filters.First().Plate.Value,
                            ParentId = parent.Id,
                            SlotId = slot.Name,
                        });
                    }
                }
            }
            else if (template.Properties.StackSlots != null)
            {
                var stack = template.Properties.StackSlots.First();
                output.Add(new Item
                {
                    Id = new MongoId(),
                    ParentId = parent.Id,
                    Template = stack.Properties.Filters.First().Filter.First(),
                    SlotId = "cartridges",
                    Upd = new Upd { StackObjectsCount = stack.MaxCount.Value },
                });
            }
        }

        public BarterScheme AddAssortBarter(string id, string value)
        {
            id = id switch
            {
                "USD" => ItemTpl.MONEY_DOLLARS,
                "RUB" => ItemTpl.MONEY_ROUBLES,
                "EUR" => ItemTpl.MONEY_EUROS,
                "GP" => ItemTpl.MONEY_GP_COIN,
                _ => (MongoId)id
            };
             BarterScheme barterScheme = new()
            {
                Count = ParseDouble(value),
                Template = id
            };
            return barterScheme;
        }
        public Item AddAssortItem(string tpl)
        {
            Item item = new()
            {
                Upd = new Upd
                {
                    UnlimitedCount = true,
                    StackObjectsCount = 99999
                },
                Id = new MongoId(),
                Template = tpl,
                ParentId = "hideout",
                SlotId = "hideout"
            };
            return item;
        }


        public void Fixfields(string[] variables, int start = 0)
        {
            for (int i = start; i < variables.Length; i++)
            {
                variables[i] = variables[i] switch
                {
                    "_props" => "Properties",
                    "_max_count" => "MaxCount",
                    "_required" => "Required",
                    "_proto" => "Prototype",
                    "_mergeSlotWithChildren" => "MergeSlotWithChildren",
                    "effects_health" => "EffectsHealth",
                    "effects_damage" => "EffectsDamage",
                    _ => variables[i]
                };
                if (!string.IsNullOrEmpty(variables[i]) && char.IsLower(variables[i][0]) && variables[i] != "shotgunDispersion" && variables[i] != "explDelay") //Last two because there is uppercase and lower case variants exist in DB.
                {
                    variables[i] = char.ToUpper(variables[i][0]) + variables[i].Substring(1); //Attempt to compensate that we require upper case while Item Finder provide lowercase.
                }
            }
        }
        // Individual Item Changer, IIC - all the magic goes here, it cycles through lists, makes lines, splits lines into variables, read through them, applies whether directly or after basic math option.
        // Basically home cooked interpreter with own syntax that utilises reflection to apply changes to Items.json
        public void IDChanger(string[] variables, Dictionary<MongoId, TemplateItem> items)
        {
            try
            {
                //Stripping last number as field we replace/expression with
                string last = variables.Last();
                // Also accept compact syntax: ID:Path:Object[1,2,3]
                string[] path = variables.Skip(1).Take(variables.Length - 2).ToArray();
                int literalStart = last.IndexOf('[');
                if (literalStart > 0 && last.EndsWith("]"))
                {
                    // Compact form: ID:Path:Member[1,2,3]
                    path = path.Append(last.Substring(0, literalStart)).ToArray();
                    last = last.Substring(literalStart);
                }
                else if (literalStart == 0 && last.EndsWith("]") && path.Length == 0 && variables.Length >= 3)
                {
                    // Colon-separated root-member form: ID:Member:[1,2,3]
                    path = new[] { variables[1] };
                }
                SetNestedValue(items[variables[0]].Properties, path, last);
            }
            catch (Exception e)
            {
                logger.Error("[SVM] Advanced Features - IIC: failed to load, error of the code:\n" + e);
            }
        }

        public void GlobalChanger(string[] variables, GlobalConfig globals)
        {
            try
            {
                if (variables.Length < 2)
                    throw new ArgumentException("Expected path and value.");

                string last = variables[^1];

                // Global editor has no leading ID.
                string[] path = variables.Take(variables.Length - 1).ToArray();

                // Compact syntax: Member[1,2,3]
                int literalStart = last.IndexOf('[');

                if (literalStart > 0 && last.EndsWith("]"))
                {
                    path = path.Append(last.Substring(0, literalStart)).ToArray();
                    last = last.Substring(literalStart);
                }

                SetNestedValue(globals, path, last);
            }
            catch (Exception e)
            {
                logger.Error("[SVM] Advanced Features - Global editor: failed to load, error of the code:\n" + e);
            }
        }
        //This is scary
        //What is does is cycle through layers, checking whether it's operand, property or dataset/collection/dictionary/hashset, then adds stringValue on last member of Path and applies it to root which is our items
        public static void SetNestedValue(object obj, string[] path, string stringValue)
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            if (path == null || path.Length == 0)
                throw new ArgumentException("Path cannot be empty.", nameof(path));

            string? operation = null;
            if (path.Length > 1 && new[] { "+", "-", "*", "/", "=" }.Contains(path[^1]))
            {
                operation = path[^1];
                path = path.Take(path.Length - 1).ToArray();
            }

            SetNestedValueRecursive(obj, path, 0, stringValue, operation);
        }

        // Returns the updated value so value types (structs) can be written back
        // through every parent in the path.
        private static object SetNestedValueRecursive(
            object current, string[] path, int depth, string stringValue, string? operation)
        {
            string part = path[depth];
            bool isLast = depth == path.Length - 1;
            Type currentType = current.GetType();

            if (current is IDictionary dictionary)
            {
                Type[] args = currentType.GetGenericArguments();
                Type keyType = args.Length > 0 ? args[0] : typeof(string);
                Type valueType = args.Length > 1 ? args[1] : typeof(object);
                object key = keyType.IsEnum
                    ? Enum.Parse(keyType, part, true)
                    : ConvertStringToType(part, keyType);

                object? oldValue = dictionary[key];
                object newValue = isLast
                    ? ConvertStringToTypeOrCollection(stringValue, valueType, oldValue, operation)
                    : SetNestedValueRecursive(oldValue!, path, depth + 1, stringValue, operation);

                dictionary[key] = newValue;
                return current;
            }

            if (current is IEnumerable enumerable && current is not string)
            {
                Type elementType = currentType.IsArray
                    ? currentType.GetElementType()!
                    : currentType.GetGenericArguments().FirstOrDefault() ?? typeof(object);

                if (!int.TryParse(part, out int index))
                    throw new InvalidOperationException($"'{part}' is not a valid index for IEnumerable.");

                var values = enumerable.Cast<object?>().ToList();
                if (index < 0 || index >= values.Count)
                    throw new IndexOutOfRangeException($"Index {index} out of range.");

                object? oldValue = values[index];
                object? newValue = isLast
                    ? ConvertStringToTypeOrCollection(stringValue, elementType, oldValue, operation)
                    : SetNestedValueRecursive(oldValue!, path, depth + 1, stringValue, operation);

                if (currentType.IsArray)
                {
                    ((Array)current).SetValue(newValue, index);
                }
                else if (current is IList list)
                {
                    list[index] = newValue;
                }
                else if (IsHashSet(current))
                {
                    // HashSet has no indexer. Rebuild it when an indexed element is changed.
                    Type setType = currentType;
                    object replacement = Activator.CreateInstance(setType)!;
                    MethodInfo add = setType.GetMethod("Add")!;
                    for (int i = 0; i < values.Count; i++)
                        add.Invoke(replacement, new[] { i == index ? newValue : values[i] });
                    current = replacement;
                }
                else
                {
                    throw new NotSupportedException($"Indexed updates are not supported for {currentType.FullName}.");
                }

                return current;
            }

            MemberInfo member = GetMember(current, part);
            Type memberType = member is PropertyInfo property
                ? property.PropertyType
                : ((FieldInfo)member).FieldType;
            object? oldMemberValue = member is PropertyInfo propertyInfo
                ? propertyInfo.GetValue(current)
                : ((FieldInfo)member).GetValue(current);

            object updatedValue = isLast
                ? ConvertStringToTypeOrCollection(stringValue, memberType, oldMemberValue, operation)
                : SetNestedValueRecursive(oldMemberValue!, path, depth + 1, stringValue, operation);

            SetMemberValue(current, member, updatedValue);
            return current;
        }

        private static bool IsHashSet(object value)
        {
            if (value == null) return false;
            var type = value.GetType();
            return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(HashSet<>);
        }

        private static object ConvertStringToTypeOrCollection(string strValue, Type targetType, object? existingValue = null, string? operation = null)
        {
            string trimmed = strValue.Trim();

            // Struct/object literals:
            // [1,2,3]          -> public members in declaration order
            // [X,1,Y,2,Z,3]    -> explicit member/value pairs -
            if (targetType.IsValueType && !targetType.IsPrimitive && !targetType.IsEnum
                && targetType != typeof(decimal) && targetType != typeof(DateTime)
                && trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                return CreateStructFromLiteral(trimmed, targetType, existingValue);
            }

            // Collection handling
            if (typeof(IEnumerable).IsAssignableFrom(targetType) && targetType != typeof(string)
                && strValue.Trim().StartsWith("[") && strValue.Trim().EndsWith("]"))
            {
                Type elementType = targetType.IsArray
                    ? targetType.GetElementType()!
                    : targetType.GetGenericArguments().FirstOrDefault() ?? typeof(object);

                var newElements = strValue.Trim('[', ']')
                                          .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                          .Select(s => ConvertStringToType(s, elementType))
                                          .ToList();

                if (operation == "+")
                {
                    if (existingValue == null)
                        existingValue = CreateEmptyCollection(targetType, elementType);

                    if (IsHashSet(existingValue))
                    {
                        var addMethod = existingValue.GetType().GetMethod("Add")!;
                        foreach (var e in newElements) addMethod.Invoke(existingValue, new[] { e });
                        return existingValue;
                    }
                    else if (existingValue is IList list && !list.IsFixedSize)
                    {
                        foreach (var e in newElements) list.Add(e);
                        return existingValue;
                    }
                    else if (existingValue.GetType().IsArray)
                    {
                        var arr = (Array)existingValue;
                        var newArr = Array.CreateInstance(elementType, arr.Length + newElements.Count);
                        arr.CopyTo(newArr, 0);
                        for (int j = 0; j < newElements.Count; j++) newArr.SetValue(newElements[j], arr.Length + j);
                        return newArr;
                    }
                }
                else if (operation == "-")
                {
                    if (existingValue == null)
                        existingValue = CreateEmptyCollection(targetType, elementType);

                    if (IsHashSet(existingValue))
                    {
                        var addMethod = existingValue.GetType().GetMethod("Remove")!;
                        foreach (var e in newElements) addMethod.Invoke(existingValue, new[] { e });
                        return existingValue;
                    }
                    else if (existingValue is IList list && !list.IsFixedSize)
                    {
                        foreach (var e in newElements) list.Remove(e);
                        return existingValue;
                    }
                    else
                    {
                        var kept = ((Array)existingValue).Cast<object>()
                            .Where(x => !newElements.Contains(x))
                            .ToList();
                        return CreateCollectionFromElements(targetType, elementType, kept);
                    }
                }
                else // "=" or null operation => replace
                {
                    return CreateCollectionFromElements(targetType, elementType, newElements);
                }
            }

            // Primitive / Enum / string
            if (operation != null && operation != "=" && IsNumericType(targetType))
            {
                Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

                object operand = underlying == typeof(float) || underlying == typeof(double)
                    ? Convert.ToDouble(strValue, CultureInfo.InvariantCulture)
                    : Convert.ToDecimal(strValue, CultureInfo.InvariantCulture);

                object result = ApplyOperation(existingValue!, operand, operation);

                return Convert.ChangeType(result, underlying, CultureInfo.InvariantCulture);
            }

            object converted = ConvertStringToType(strValue, targetType);

            if (operation != null && operation != "=")
            {
                converted = ApplyOperation(existingValue!, converted, operation);
            }

            return converted;
        }

        private static bool IsNumericType(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;

            // Enums report an integer TypeCode, so exclude them
            if (type.IsEnum) return false;

            return Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;
        }
        private static object CreateStructFromLiteral(string literal, Type targetType, object? existingValue)
        {
            string inner = literal.Substring(1, literal.Length - 2).Trim();
            string[] tokens = inner.Length == 0
                ? Array.Empty<string>()
                : inner.Split(',').Select(x => x.Trim()).ToArray();

            object instance = existingValue ?? Activator.CreateInstance(targetType)!;

            // Even token count is interpreted as explicit name/value pairs.
            bool named = tokens.Length > 0 && tokens.Length % 2 == 0
                && tokens.Where((_, i) => i % 2 == 0)
                         .All(name => targetType.GetProperty(name,
                             BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase) != null
                             || targetType.GetField(name,
                             BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase) != null);

            if (named)
            {
                for (int i = 0; i < tokens.Length; i += 2)
                {
                    MemberInfo member = GetMemberIgnoreCase(targetType, tokens[i]);
                    Type memberType = member is PropertyInfo p ? p.PropertyType : ((FieldInfo)member).FieldType;
                    object value = ConvertStringToTypeOrCollection(tokens[i + 1], memberType);
                    SetMemberValue(instance, member, value);
                }
                return instance;
            }

            MemberInfo[] members = targetType
                .GetMembers(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => (m is PropertyInfo p && p.GetIndexParameters().Length == 0 && p.SetMethod != null)
                         || (m is FieldInfo f && !f.IsInitOnly && !f.IsStatic))
                .OrderBy(m => m.MetadataToken)
                .ToArray();

            if (tokens.Length != members.Length)
                throw new FormatException(
                    $"Struct literal for {targetType.Name} has {tokens.Length} values; expected {members.Length}.");

            for (int i = 0; i < members.Length; i++)
            {
                Type memberType = members[i] is PropertyInfo p
                    ? p.PropertyType
                    : ((FieldInfo)members[i]).FieldType;
                object value = ConvertStringToTypeOrCollection(tokens[i], memberType);
                SetMemberValue(instance, members[i], value);
            }

            return instance;
        }

        private static MemberInfo GetMemberIgnoreCase(Type type, string name)
        {
            MemberInfo? member = type.GetProperty(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            member ??= type.GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            return member ?? throw new MissingMemberException($"Member '{name}' not found in {type.Name}.");
        }

        private static object CreateEmptyCollection(Type targetType, Type elementType)
        {
            Type concreteType = GetConcreteCollectionType(targetType, elementType);

            if (concreteType.IsArray)
                return Array.CreateInstance(elementType, 0);

            return Activator.CreateInstance(concreteType)!;
        }

        private static object CreateCollectionFromElements(Type targetType, Type elementType, List<object> elements)
        {
            Type concreteType = GetConcreteCollectionType(targetType, elementType);

            if (concreteType.IsArray)
            {
                var arr = Array.CreateInstance(elementType, elements.Count);
                for (int i = 0; i < elements.Count; i++) arr.SetValue(elements[i], i);
                return arr;
            }

            if (concreteType.IsGenericType && concreteType.GetGenericTypeDefinition() == typeof(HashSet<>))
            {
                var hashSet = Activator.CreateInstance(concreteType)!;
                var addMethod = hashSet.GetType().GetMethod("Add")!;
                foreach (var e in elements) addMethod.Invoke(hashSet, new[] { e });
                return hashSet;
            }

            var coll = (IList)Activator.CreateInstance(concreteType)!;
            foreach (var e in elements) coll.Add(e);
            return coll;
        }

        private static Type GetConcreteCollectionType(Type targetType, Type elementType)
        {
            Type concreteType = targetType;

            if (targetType.IsInterface || targetType.IsAbstract)
            {
                if (typeof(IEnumerable<>).MakeGenericType(elementType).IsAssignableFrom(targetType) ||
                    typeof(IList<>).MakeGenericType(elementType).IsAssignableFrom(targetType) ||
                    typeof(ICollection<>).MakeGenericType(elementType).IsAssignableFrom(targetType))
                {
                    concreteType = typeof(List<>).MakeGenericType(elementType);
                }
                else if (typeof(HashSet<>).MakeGenericType(elementType).IsAssignableFrom(targetType))
                {
                    concreteType = typeof(HashSet<>).MakeGenericType(elementType);
                }
            }
            return concreteType;
        }
        private static MemberInfo GetMember(object obj, string name)
        {
            var type = obj.GetType();
            var member = (MemberInfo?)type.GetProperty(name) ?? type.GetField(name) as MemberInfo;
            if (member == null)
                throw new MissingMemberException($"Member '{name}' not found in {type.Name}");
            return member;
        }
        private static void SetMemberValue(object obj, MemberInfo member, object value)
        {
            if (member is PropertyInfo pi) pi.SetValue(obj, value);
            else if (member is FieldInfo fi) fi.SetValue(obj, value);
        }
        private static object ConvertStringToType(string strValue, Type targetType)
        {
            if (targetType == typeof(string)) return strValue;

            var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (underlying.IsEnum)
                return Enum.Parse(underlying, strValue, true);
            if (underlying == typeof(MongoId))
                return (MongoId)strValue;

            if (underlying == typeof(Guid))
                return Guid.Parse(strValue);

            if (typeof(IConvertible).IsAssignableFrom(underlying))
                return Convert.ChangeType(strValue, underlying, CultureInfo.InvariantCulture);

            var ctor = underlying.GetConstructor(new[] { typeof(string) });
            if (ctor != null)
                return ctor.Invoke(new object[] { strValue });

            throw new InvalidCastException($"Cannot convert string '{strValue}' to {underlying.FullName}");
        }
        private static object ApplyOperation(object oldValue, object newValue, string? operation)
        {
            if (operation == null || operation == "=")
                return newValue;

            dynamic a = oldValue;
            dynamic b = newValue;

            return operation switch
            {
                "+" => a + b,
                "-" => a - b,
                "*" => a * b,
                "/" => a / b,
                _ => newValue
            };
        }
    }
}

