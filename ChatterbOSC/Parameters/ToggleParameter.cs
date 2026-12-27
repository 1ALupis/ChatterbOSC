using ChatterbOSC.Actions;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Parameters;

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

    public ActionResult Toggle()
    {
        Value = !Value;
        return ActionResult.Success;
    }

    public ActionResult Enable()
    {
        if (Value)
        {
            return ActionResult.Skipped;
        }
        Value = true;
        return ActionResult.Success;
    }

    public ActionResult Disable()
    {
        if (!Value)
        {
            return ActionResult.Skipped;
        }
        Value = false;
        return ActionResult.Success;
    }

    public ActionResult Reset()
    {
        if (Value == DefaultValue)
        {
            return ActionResult.Skipped;
        }
        Value = DefaultValue;
        return ActionResult.Success;
    }
}
