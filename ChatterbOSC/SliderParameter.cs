using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ChatterbOSC;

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

    public void Increase()
    {
        Value = Math.Clamp(Value + Step, Min, Max);
    }

    public void Decrease()
    {
        Value = Math.Clamp(Value - Step, Min, Max);
    }

    public void Reset()
    {
        Value = DefaultValue;
    }
}
