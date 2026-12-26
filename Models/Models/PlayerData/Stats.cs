namespace Greed.Models.PlayerData
{
    public class Stats : Clamper
    {
        public int MaxHydration { get; set => SetClamped(ref field, value, 10, 2000); } = 100;
        public int MaxEnergy { get; set => SetClamped(ref field, value, 10, 2000); } = 100;
    }
}
