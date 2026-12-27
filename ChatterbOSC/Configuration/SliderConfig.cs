using ChatterbOSC.Parameters;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Configuration
{
    public class SliderConfig : IParameterConfig
    {
        public string Name { get; set; } = "";
        public float? DefaultValue { get; set; }
        public float Step { get; set; } = 0.1f;
        public float Min { get; set; } = 0f;
        public float Max { get; set; } = 1f;
        public ParameterFormat Format { get; set; } = ParameterFormat.Percentage;

        public SliderConfig()
        {
        }

        public SliderConfig(SliderConfig original)
        {
            Name = original.Name;
            DefaultValue = original.DefaultValue;
            Step = original.Step;
            Min = original.Min;
            Max = original.Max;
            Format = original.Format;
        }
    }
}
