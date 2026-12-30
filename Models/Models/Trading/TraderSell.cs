namespace Greed.Models.Trading
{
    public class TraderSell : Clamper
    {
        public double Ragman { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Peacekeeper { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Prapor { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Jaeger { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Mechanic { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Skier { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Ref { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
        public double Therapist { get; set => SetClamped(ref field, value, 0.01, 10); } = 1;
    }
}
