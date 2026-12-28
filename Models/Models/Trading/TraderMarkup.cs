namespace Greed.Models.Trading
{
    public class TraderMarkup : Clamper
    {
        public int Ragman { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int Peacekeeper { get; set => SetClamped(ref field, value, 0, 100); } = 36;
        public int Fence { get; set => SetClamped(ref field, value, 0, 100); } = 24;
        public int Prapor { get; set => SetClamped(ref field, value, 0, 100); } = 40;
        public int Jaeger { get; set => SetClamped(ref field, value, 0, 100); } = 48;
        public int Ref { get; set => SetClamped(ref field, value, 0, 100); } = 45;
        public int Mechanic { get; set => SetClamped(ref field, value, 0, 100); } = 56;
        public int Skier { get; set => SetClamped(ref field, value, 0, 100); } = 39;
        public int Therapist { get; set => SetClamped(ref field, value, 0, 100); } = 51;
    }
}
