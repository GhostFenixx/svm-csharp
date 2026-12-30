namespace Greed.Models.Raiding
{
    public class Exfils : Clamper
    {
        public int CarSandbox { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CarShoreline { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CoopPaidSandbox { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CoopPaidShoreline { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CoopPaidStreets { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CoopPaidLighthouse { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CarLighthouse { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CarExtractTime { get; set => SetClamped(ref field, value, 5, 240); } = 60;
        public bool ArmorExtract { get; set; }
        public bool CoopPaid { get; set; }
        public bool FenceGift { get; set; }
        public int CoopPaidInterchange { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CoopPaidWoods { get; set => SetClamped(ref field, value, 0, 100000); } = 20000;
        public int CoopPaidReserve { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;

        public bool DisableTransits { get; set; }
        public bool NoBackpack { get; set; }
        public bool FreeCoop { get; set; }
        public int CarInterchange { get; set => SetClamped(ref field, value, 0, 100000); } = 20000;
        public int CarWoods { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CarStreets { get; set => SetClamped(ref field, value, 0, 100000); } = 5000;
        public int CarCustoms { get; set => SetClamped(ref field, value, 0, 100000); } = 20000;
        public int CoopPaidCustoms { get; set => SetClamped(ref field, value, 0, 100000); } = 20000;
        public bool ExtendedExtracts { get; set; }
        public bool ChanceExtracts { get; set; }
        public bool GearExtract { get; set; }
    }
}
