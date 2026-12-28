namespace Greed.Models.AI
{
    public class AIChance : Clamper //Hmm...I'm starting to think it would be smarter to set 'chance' as one field and then just inherit the clamp under interface, shouldn't be much of a difference performance wise?
    {
        public int KolontayStreets { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int KolontayGZ { get; set => SetClamped(ref field, value, 0, 100); } = 0;
        public bool ForcePartisan { get; set; }
        public bool ForceGoons{ get; set; }
        public bool DisableWeeklyBoss { get; set; } = true;
        public int PartisanCustoms { get; set => SetClamped(ref field, value, 0, 100); } = 25;
        public int PartisanShoreline { get; set => SetClamped(ref field, value, 0, 100); } = 25;
        public int PartisanWoods { get; set => SetClamped(ref field, value, 0, 100); } = 25;
        public int PartisanLighthouse { get; set => SetClamped(ref field, value, 0, 100); } = 25;
        public int Kaban { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int TagillaNight { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int TagillaInterchange { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int TrioLighthouse { get; set => SetClamped(ref field, value, 0, 100); } = 35;
        public int TrioShoreline { get; set => SetClamped(ref field, value, 0, 100); } = 35;
        public int TrioWoods { get; set => SetClamped(ref field, value, 0, 100); } = 35;
        public int Zryachiy { get; set => SetClamped(ref field, value, 0, 100); } = 100;
        public int CultistCustoms { get; set => SetClamped(ref field, value, 0, 100); } = 30;
        public int CultistShoreline { get; set => SetClamped(ref field, value, 0, 100); } = 17;
        public int Trio { get; set => SetClamped(ref field, value, 0, 100); } = 35;
        public int RaiderLab { get; set => SetClamped(ref field, value, 0, 100); } = 45;
        public int RaiderReserve { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int CultistFactory { get; set => SetClamped(ref field, value, 0, 100); } = 12;
        public int CultistWoods { get; set => SetClamped(ref field, value, 0, 100); } = 25;
        public int CultistGroundZero { get; set => SetClamped(ref field, value, 0, 100); } = 2;
        public int Rogue { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int Tagilla { get; set => SetClamped(ref field, value, 0, 100); } = 50;
        public int Shturman { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int Glukhar { get; set => SetClamped(ref field, value, 0, 100); } = 60;
        public int Sanitar { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int Reshala { get; set => SetClamped(ref field, value, 0, 100); } = 75;
        public int Killa { get; set => SetClamped(ref field, value, 0, 100); } = 75;
    }
}
