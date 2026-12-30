namespace Greed.Models.PlayerData
{
    public class Player : Clamper
    {
        public bool EnableFatigue { get; set => SetProperty(ref field, value); }
        public Stats PMCStats { get; set; } 
        public CharXP CharXP { get; set; }

        public XPEditions XPEditions { get; set; }
        public XPEditions TeamXPEditions { get; set; }
        public RaidMult RaidMult { get; set; }
        public bool EnableStats { get; set => SetProperty(ref field, value); }
        public Skills Skills { get; set; }
        public bool FallDamage { get; set; }
        public double BlackStomach { get; set; } = 5;
        public double HydrationLoss { get; set => SetClamped(ref field, value, 0.01, 20); } = 1;
        public double EnergyLoss { get; set => SetClamped(ref field, value, 0.01, 20); } = 1;
        public bool EnableHealth { get; set => SetProperty(ref field, value); }
        public double SkillProgMult { get; set; } = 0.65;
        public Health Health { get; set; }
        public double WeaponSkillMult { get; set; } = 1.65;
        public bool EnablePlayer { get; set => SetProperty(ref field, value); }
        public DiedHealth DiedHealth { get; set; }
        public int MaxStaminaLegs { get; set; } = 115;
        public int MaxStaminaHands { get; set; } = 80;
        public bool EnableStaminaHands { get; set => SetProperty(ref field, value); }
        public bool EnableStaminaLegs { get; set => SetProperty(ref field, value); }
        public double RegenStaminaLegs { get; set; } = 4.5;
        public double RegenStaminaHands { get; set; } = 2.1;
        public int JumpConsumption { get; set; } = 14;
        public int SprintConsumption { get; set; } = 4;
        public int LayToStand { get; set; } = 10;
        public int CrouchToStand { get; set; } = 11;
        public double Standing { get; set; } = 1;
        public double LayingDown { get; set; } = 0.15;
        public double Crouching { get; set; } = 0.75;
        public bool UnlimitedStamina { get; set; }

        public Player()
        {
            PMCStats = new Stats();
            CharXP = new CharXP();
            RaidMult = new RaidMult();
            Skills = new Skills();
            Health = new Health()
            {
                Head = 35,
                Chest = 85,
                Stomach = 70,
                LeftArm = 60,
                LeftLeg = 65,
                RightArm = 60,
                RightLeg = 65
            };
            XPEditions = new XPEditions()
            {
                Standard = 0,
                LeftBehind = 7,
                PrepareForEscape = 9,
                EdgeOfDarkness = 12,
                Unheard = 20
            };
            TeamXPEditions = new XPEditions()
            {
                Standard = 0,
                LeftBehind = 0,
                PrepareForEscape = 0,
                EdgeOfDarkness = 0,
                Unheard = 20
            };
            DiedHealth = new DiedHealth();
        }
    }
}
