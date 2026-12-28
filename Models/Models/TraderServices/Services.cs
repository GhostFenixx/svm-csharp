using System.Security.Cryptography.X509Certificates;

namespace Greed.Models.TraderServices
{
    public class Services : Clamper
    {
        public RepairBox RepairBox { get; set; }
        public Insurance Prapor { get; set; }
        public Insurance Jaeger { get; set; }
        public Insurance Therapist { get; set; }
        public bool EnableHealMarkup { get; set => SetProperty(ref field, value); }
        public bool EnableInsurance { get; set => SetProperty(ref field, value); }
        public bool EnableTimeOverride { get; set => SetProperty(ref field, value); }
        public int FreeHealLvl { get; set; } = 10;
        public int FreeHealRaids { get; set; } = 30;
        public int InsuranceInterval { get; set; } = 600;
        public int InsuranceTimeOverride { get; set; } = 30;
        public int InsuranceAttachmentChance { get; set; } = 10;
        public double TherapistLvl1 { get; set; } = 3.15;
        public double TherapistLvl2 { get; set; } = 3.1;
        public double TherapistLvl3 { get; set; } = 3.05;
        public double TherapistLvl4 { get; set; } = 3.5;

        public bool EnableServices { get; set => SetProperty(ref field, value); }
        public bool EnableRepair { get; set => SetProperty(ref field, value); }
        public bool ClothesAnySide { get; set => SetProperty(ref field, value); }
        public bool ClothesLevelUnlock { get; set => SetProperty(ref field, value); }
        public bool ClothesFree { get; set => SetProperty(ref field, value); }
        public bool ScavClothes { get; set => SetProperty(ref field, value); }
        public Services()
        {
            RepairBox = new RepairBox();
            Prapor = new Insurance()
            {
                Lv1 = 21,
                Lv2 = 20,
                Lv3 = 19,
                Lv4 = 18,
                StorageTime = 168,
                ReturnTimeMin = 12,
                ReturnTimeMax = 20,
                ReturnChance = 85
            };
            Jaeger = new Insurance()
            {
                Lv1 = 45,
                Lv2 = 43,
                Lv3 = 41,
                Lv4 = 39,
                StorageTime = 24,
                ReturnTimeMin = 1,
                ReturnTimeMax = 2,
                ReturnChance = 95
            };
            Therapist = new Insurance()
            {
                Lv1 = 28,
                Lv2 = 27,
                Lv3 = 26,
                Lv4 = 23,
                StorageTime = 240,
                ReturnTimeMin = 6,
                ReturnTimeMax = 10,
                ReturnChance = 95
            };
        }
    }
}
