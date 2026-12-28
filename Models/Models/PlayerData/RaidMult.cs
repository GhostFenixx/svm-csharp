namespace Greed.Models.PlayerData
{
    public class RaidMult : Clamper
    {
        public double MIA { get; set => SetClamped(ref field, value, 0.01, 20); } = 0.75;
        public double Runner { get; set => SetClamped(ref field, value, 0.01, 20); } = 1.5;
        public double Survived { get; set => SetClamped(ref field, value, 0.01, 20); } = 1.5;
        public double Killed { get; set => SetClamped(ref field, value, 0.01, 20); } = 0.75;
    }
}
