namespace Greed.Models.Trading
{
    public class Traders : Clamper
    {
        public Fence Fence { get; set; }
        public int QuestRedeemDefault { get; set => SetClamped(ref field, value, 0, 720); } = 48;
        public int QuestRedeemUnheard { get; set => SetClamped(ref field, value, 0, 720); } = 72;
        public TraderMarkup TraderMarkup { get; set; }
        public TraderSell TraderSell { get; set; }
        public int MinDurabSell { get; set => SetClamped(ref field, value, 0, 100); } = 60;
        public bool RemoveTimeCondition { get; set; }
        public bool AllQuestsAvailable { get; set; }
        public double BarterOffers { get; set => SetClamped(ref field, value, 0, 10); } = 1;
        public double CurrencyOffers { get; set => SetClamped(ref field, value, 0, 10); } = 1;
        public double BarterRestrictions { get; set; } = 1;
        public double CurrencyRestrictions { get; set; } = 1;
        public bool RandomizeAssort { get; set; }
        public bool UnlockQuestAssort { get; set; }

        public bool UnlockBaseTraders { get; set; }
        public bool EnableTraders { get; set => SetProperty(ref field, value); }
        public bool FIRRestrictsQuests { get; set; }
        //public bool TradersLvl4 { get; set; }
        public bool TradersStanding { get; set; }
        public bool TradersLevel { get; set; }
        public bool TradersCurrency { get; set; }
        public bool FIRTrade { get; set; }
        public double PlantingTime { get; set => SetClamped(ref field, value, 0.1, 5); } = 1;
        public bool UnlockJaeger { get; set; }
        public bool UnlockRef { get; set; }
        public LightKeeper LightKeeper { get; set; }

        public Traders()
        {
            LightKeeper = new LightKeeper();
            Fence = new Fence();
            TraderMarkup = new TraderMarkup();
            TraderSell = new TraderSell();
        }
    }
}
