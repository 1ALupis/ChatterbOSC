using ChatterbOSC.Parameters;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Configuration
{
    public class ToggleConfig : IParameterConfig
    {
        public string Name { get; set; } = "";
        public bool? DefaultValue { get; set; }

        public ToggleConfig()
        {
        }

        public ToggleConfig(ToggleConfig original)
        {
            Name = original.Name;
            DefaultValue = original.DefaultValue;
        }
    }
}
