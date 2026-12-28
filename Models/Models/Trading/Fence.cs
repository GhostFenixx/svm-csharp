namespace Greed.Models.Trading
{
    public class Fence : Clamper
    {
        public bool EnableFence { get; set => SetProperty(ref field, value); }
        public int ArmorDurability_Max { get; set => SetClamped(ref field, value, 0, 100); } = 100;
        public int GunDurability_Max { get; set => SetClamped(ref field, value, 0, 100); } = 100;
        public int ArmorDurability_Min { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int GunDurability_Min { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public double PriceMult { get; set => SetClamped(ref field, value, 0, 10); } = 1.62;
        public int PremiumAmountOnSale { get; set => SetClamped(ref field, value, 0, 500); } = 20;
        public int PresetCount { get; set => SetClamped(ref field, value, 0, 25); } = 5;
        public int StockTime_Min { get; set => SetClamped(ref field, value, 2, 600); } = 50;
        public int StockTime_Max { get; set => SetClamped(ref field, value, 3, 600); } = 150;
        public int AmountOnSale { get; set => SetClamped(ref field, value, 0, 500); } = 140;
        public double PresetMult { get; set; } = 1.62;
    }
}
