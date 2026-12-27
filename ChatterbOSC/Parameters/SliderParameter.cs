using ChatterbOSC.Actions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ChatterbOSC.Parameters;

public class SliderParameter : IAvatarParameter
{
    public string Name { get; }

    public float Value { get; private set; }
    public float DefaultValue { get; }
    public float Step { get; }
    public float Min { get; }
    public float Max { get; }
    public ParameterFormat Format { get; }

    public SliderParameter(string name, float value, float step, float min, float max, ParameterFormat format)
    {
        Name = name;
        Step = step;
        Min = min;
        Max = max;
        DefaultValue = Math.Clamp(value, Min, Max);
        Value = DefaultValue;
        Format = format;
    }

    public string GetFormattedValue()
    {
        switch (Format)
        {
            case ParameterFormat.Percentage:
                return $"{Value:P0}";

            case ParameterFormat.Meters:
                return $"{Value:F2} m";

            case ParameterFormat.Number:
                return $"{Value:F2}";

            default:
                return Value.ToString();

        }

    }

    public ActionResult Increase(float? step = null, float? limit = null)
    {
        float effectiveStep = step ?? Step;
        float effectiveLimit = limit ?? Max;

        if (Value >= effectiveLimit)
        {
            return ActionResult.Skipped;
        }

        Value = Math.Min(Value + effectiveStep, effectiveLimit);

        return ActionResult.Success;
    }

    public ActionResult Decrease(float? step = null, float? limit = null)
    {
        float effectiveStep = step ?? Step;
        float effectiveLimit = limit ?? Min;

        if (Value <= effectiveLimit)
        {
            return ActionResult.Skipped;
        }

        Value = Math.Max(Value - effectiveStep, effectiveLimit);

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
