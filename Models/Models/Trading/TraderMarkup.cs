namespace Greed.Models.Trading
{
    public class TraderMarkup : Clamper
    {
        public int Ragman { get; set => SetClamped(ref field, value, 0, 100); } = 62;
        public int Peacekeeper { get; set => SetClamped(ref field, value, 0, 100); } = 45;
        public int Fence { get; set => SetClamped(ref field, value, 0, 100); } = 40;
        public int Prapor { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int Jaeger { get; set => SetClamped(ref field, value, 0, 100); } = 60;
        public int Ref { get; set => SetClamped(ref field, value, 0, 100); } = 56;
        public int Mechanic { get; set => SetClamped(ref field, value, 0, 100); } = 56;
        public int Skier { get; set => SetClamped(ref field, value, 0, 100); } = 49;
        public int Therapist { get; set => SetClamped(ref field, value, 0, 100); } = 63;
    }
}
