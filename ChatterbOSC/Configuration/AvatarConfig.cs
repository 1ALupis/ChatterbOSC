using ChatterbOSC.Actions;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;

namespace ChatterbOSC.Configuration
{
    public class AvatarConfig
    {
        public bool InheritUniversal { get; set; } = true;
        public List<SliderConfig> Sliders { get; set; } = new();
        public List<ToggleConfig> Toggles { get; set; } = new();
        public Dictionary<string, List<TriggerAction>> Triggers { get; set; } = new();

        public Dictionary<string, TriggerInheritance> InheritanceModes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
