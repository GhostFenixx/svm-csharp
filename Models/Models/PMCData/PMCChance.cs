namespace Greed.Models.PMCData
{
    public class PMCChance : Clamper
    {
        public int PMCNamePrefix { get; set => SetClamped(ref field, value, 0, 100); } = 15;
        public int PMCAllNamePrefix { get; set => SetClamped(ref field, value, 0, 100); } = 5;
        public int PMCLooseWep { get; set => SetClamped(ref field, value, 0, 100); } = 15;
        public int HostileSamePMC { get; set => SetClamped(ref field, value, 0, 100); } = 85;
        public int HostilePMC { get; set => SetClamped(ref field, value, 0, 100); } = 100;
        public int PMCWepEnhance { get; set => SetClamped(ref field, value, 0, 100); } = 5;
    }
}
