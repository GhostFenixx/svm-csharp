using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Greed.Models.ItemData
{
   public class Keys : Clamper
    {
        public bool EnableKeys { get; set => SetProperty(ref field, value); }
        public bool AvoidSingleKeyCards { get; set => SetProperty(ref field, value); }
        public bool IgnoreAccessCard { get; set => SetProperty(ref field, value); }
        public bool AvoidSingleKeys { get; set => SetProperty(ref field, value); }
        public bool AvoidMarkedKeys { get; set => SetProperty(ref field, value); }
        public bool AvoidResidential { get; set => SetProperty(ref field, value); }
        public bool AvoidOddKeys { get; set => SetProperty(ref field, value); }
        public double KeyUseMult { get; set => SetClamped(ref field, value, 0, 100); } = 1;
        public double KeycardUseMult { get; set => SetClamped(ref field, value, 0, 100); } = 1;
        public int KeyDurabilityThreshold { get; set => SetClamped(ref field, value, 1, 400); } = 40;
        public int KeyCardDurabilityThreshold { get; set => SetClamped(ref field, value, 1, 400); } = 10;
        public bool InfiniteKeys { get; set => SetProperty(ref field, value); }
        public bool InfiniteKeycards { get; set => SetProperty(ref field, value); }
    }
}
