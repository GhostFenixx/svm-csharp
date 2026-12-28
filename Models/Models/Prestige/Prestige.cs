using Greed.Models.PlayerData;
namespace Greed.Models.HideoutData
{

    public class Prestige
    {
        public bool EnablePrestige { get; set; }
        public PrestigeLevel FirstPrestige { get; set; }
        public PrestigeLevel SecondPrestige { get; set; }
        public PrestigeLevel ThirdPrestige { get; set; }
        public PrestigeLevel FourthPrestige { get; set; }
        public PrestigeLevel FifthPrestige { get; set; }
        public PrestigeLevel SixthPrestige { get; set; }
        public Prestige()
        {
            FirstPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 15,
                Height = 3,
                Skills = 10,
                Mastery = 10,
                Filter = false,
                Strength = 0,
                Endurance = 0,
                Charisma = 0,
                IntelligenceCenter = 0,
                Security = 0,
                RestSpace = 0,
                NutritionUnit = 0,
                Currency = 5000000,
                CurrencyType = 0,
                NewBeginning = false,
                StoryQuests = false,
                Collector = false,

            };
            SecondPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 25,
                Height = 4,
                Skills = 20,
                Mastery = 20,
                Filter = false,
                Strength = 10,
                Endurance = 10,
                Charisma = 7,
                IntelligenceCenter = 1,
                Security = 0,
                RestSpace = 2,
                NutritionUnit = 2,
                Currency = 10000000,
                CurrencyType = 0,
                NewBeginning = true,
                StoryQuests = true,
                Collector = false,
            };
            ThirdPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 35,
                Height = 5,
                Skills = 30,
                Mastery = 30,
                Filter = false,
                Strength = 10,
                Endurance = 10,
                Charisma = 7,
                IntelligenceCenter = 1,
                Security = 0,
                RestSpace = 2,
                NutritionUnit = 2,
                Currency = 15000000,
                CurrencyType = 0,
                NewBeginning = true,
                StoryQuests = true,
                Collector = false,
            };
            FourthPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 40,
                Height = 6,
                Skills = 40,
                Mastery = 40,
                Filter = false,
                Strength = 15,
                Endurance = 15,
                Charisma = 12,
                IntelligenceCenter = 1,
                Security = 0,
                RestSpace = 2,
                NutritionUnit = 2,
                Currency = 15000000,
                CurrencyType = 0,
                NewBeginning = true,
                StoryQuests = true,
                Collector = false,
            };
            FifthPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 47,
                Height = 7,
                Skills = 50,
                Mastery = 50,
                Filter = false,
                Strength = 0,
                Endurance = 0,
                Charisma = 0,
                IntelligenceCenter = 2,
                Security = 3,
                RestSpace = 3,
                NutritionUnit = 0,
                Currency = 20000000,
                CurrencyType = 0,
                NewBeginning = true,
                StoryQuests = true,
                Collector = true,
            };
            SixthPrestige = new PrestigeLevel()
            {
                Enable = false,
                Level = 47,
                Height = 8,
                Skills = 50,
                Mastery = 50,
                Filter = false,
                Strength = 0,
                Endurance = 0,
                Charisma = 0,
                IntelligenceCenter = 2,
                Security = 3,
                RestSpace = 3,
                NutritionUnit = 0,
                Currency = 20000000,
                CurrencyType = 0,
                NewBeginning = true,
                StoryQuests = true,
                Collector = true,
            };
        }
    }
    public class PrestigeLevel : Clamper
    { 
        public int Level { get; set => SetClamped(ref field, value, 0, 80); }
        public int Strength { get; set => SetClamped(ref field, value, 0, 51); }
        public int Endurance { get; set => SetClamped(ref field, value, 0, 51); } 
        public int Charisma { get; set => SetClamped(ref field, value, 0, 51); } 
        public int Currency { get; set => SetClamped(ref field, value, 0, 100000000); }
        public int CurrencyType { get; set => SetClamped(ref field, value, 0, 3); }
        public int Security { get; set => SetClamped(ref field, value, 0, 3); }
        public int RestSpace { get; set => SetClamped(ref field, value, 0, 3); }
        public int IntelligenceCenter { get; set => SetClamped(ref field, value, 0, 3); }
        public int NutritionUnit { get; set => SetClamped(ref field, value, 0, 3); }
        public int Height { get; set => SetClamped(ref field, value, 0, 20); }
        public bool Filter { get; set; }
        public int Skills { get; set => SetClamped(ref field, value, 0, 100); }
        public int Mastery { get; set => SetClamped(ref field, value, 0, 100); }
        public bool NewBeginning { get; set; }
        public bool StoryQuests { get; set; }
        public bool Collector { get; set; }
        public bool Enable { get; set => SetProperty(ref field, value); }
    }
}