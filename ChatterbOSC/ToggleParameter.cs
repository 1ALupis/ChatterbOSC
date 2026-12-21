using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC;

public class ToggleParameter : IAvatarParameter
{
    public string Name { get; }
    public bool Value { get; private set; }
    public bool DefaultValue { get; }

    public ToggleParameter(string name, bool value)
    {
        Name = name;
        DefaultValue = value;
        Value = DefaultValue;
    }

    public string GetFormattedValue()
    {
        return Value ? "Enabled" : "Disabled";
    }

    public void Toggle()
    {
        Value = !Value;
    }

    public void Enable()
    {
        Value = true;
    }

    public void Disable()
    {
        Value = false;
    }

    public void Reset()
    {
        Value = DefaultValue;
    }
}
