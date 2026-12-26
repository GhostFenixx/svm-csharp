using Greed.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Greed.Models.TraderServices
{
    public class Insurance : Clamper
    {
        public double Lv1 { get; set => SetClamped(ref field, value, 0, 100); }
        public double Lv2 { get; set => SetClamped(ref field, value, 0, 100); }
        public double Lv3 { get; set => SetClamped(ref field, value, 0, 100); }
        public double Lv4 { get; set => SetClamped(ref field, value, 0, 100); }
        public int ReturnChance { get; set => SetClamped(ref field, value, 0, 100); }
        public int ReturnTimeMin { get; set => SetClamped(ref field, value, 1, 288); }
        public int ReturnTimeMax { get; set => SetClamped(ref field, value, 2, 288); }
        public int StorageTime { get; set => SetClamped(ref field, value, 2, 2880); }
    }
}
