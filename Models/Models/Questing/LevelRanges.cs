using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Greed.Models.Questing
{
    public class LevelRanges : Clamper
    {
        public int MinKills { get; set => SetClamped(ref field, value, 1, 10); }
        public int MaxKills { get; set => SetClamped(ref field, value, 2, 100); }
        public int MinItems { get; set => SetClamped(ref field, value, 1, 25); }
        public int MaxItems { get; set => SetClamped(ref field, value, 2, 25); }
        public int MinExtracts { get; set => SetClamped(ref field, value, 1, 25); }
        public int MaxExtracts { get; set => SetClamped(ref field, value, 2, 25); }
        public int MinSpecExits { get; set => SetClamped(ref field, value, 1, 25); }
        public int MaxSpecExits { get; set => SetClamped(ref field, value, 2, 25); }

    }
}
