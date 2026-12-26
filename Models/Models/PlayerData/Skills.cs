namespace Greed.Models.PlayerData
{
    public class Skills : Clamper
    {
        public int SkillFatigueReset { get; set => SetClamped(ref field, value, 1, 600); } = 200;
        public double SkillFreshEffect { get; set => SetClamped(ref field, value, 0, 20); } = 1.3;
        public int SkillFPoints { get; set => SetClamped(ref field, value, 0, 100); } = 1;
        public int SkillPointsBeforeFatigue { get; set => SetClamped(ref field, value, 0, 100); } = 3;
        public double SkillMinEffect { get; set => SetClamped(ref field, value, 0.0001, 1); } = 0.0001;
        public double SkillFatiguePerPoint { get; set => SetClamped(ref field, value, 0.01, 1); } = 0.45;
    }
}
