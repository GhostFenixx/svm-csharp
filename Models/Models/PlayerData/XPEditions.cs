using System;
using System.Collections.Generic;
using System.Text;

namespace Greed.Models.PlayerData
{
    public class XPEditions : Clamper
    {
        public int Standard { get; set => SetClamped(ref field, value, 0, 1000); } = 0;
        public int LeftBehind { get; set => SetClamped(ref field, value, 0, 1000); } = 7;
        public int PrepareForEscape { get; set => SetClamped(ref field, value, 0, 1000); } = 9;
        public int EdgeOfDarkness { get; set => SetClamped(ref field, value, 0, 1000); } = 12;
        public int Unheard { get; set => SetClamped(ref field, value, 0, 1000); } = 20;
    }
}
