namespace Greed.Models.TraderServices
{
    public class RepairBox : Clamper
    {
        public bool NoRandomRepair { get; set; }
        public bool OpGunRepair { get; set; }
        public double ArmorSkillMult { get; set => SetClamped(ref field, value, 0, 10); } = 0.1;
        public double WeaponMaintenanceSkillMult { get; set; } = 0.2;
        public double IntellectSkillMultWeaponKit { get; set; } = 0.1;
        public double IntellectSkillMultArmorKit { get; set; } = 0.1;
        public bool OpArmorRepair { get; set; }
        public double RepairMult { get; set; } = 1;
    }
}
