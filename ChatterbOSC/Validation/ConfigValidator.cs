using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Parameters;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Validation
{
    public static class ConfigValidator
    {
        public static List<ValidationMessage> ValidateAvatarConfig(AvatarConfig config, bool validateTriggerReferences = true)
        {
            List<ValidationMessage> messages = new();
            Dictionary<string, ParameterType> parameterTypes = new(StringComparer.Ordinal);
            Dictionary<string, SliderConfig> sliderConfigs = new(StringComparer.Ordinal);

            foreach (SliderConfig slider in config.Sliders)
            {
                messages.AddRange(ValidateSlider(slider));

                if (string.IsNullOrWhiteSpace(slider.Name))
                {
                    continue;
                }

                if (!parameterTypes.TryAdd(slider.Name, ParameterType.Slider))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{slider.Name}: Name already exists."));
                    continue;
                }

                sliderConfigs.Add(slider.Name, slider);
            }

            foreach (ToggleConfig toggle in config.Toggles)
            {
                messages.AddRange(ValidateToggle(toggle));

                if (!string.IsNullOrWhiteSpace(toggle.Name)
                    && !parameterTypes.TryAdd(toggle.Name, ParameterType.Toggle))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{toggle.Name}: Name already exists."));
                }
            }

            messages.AddRange(ValidateTriggers(
                config.Triggers, parameterTypes, sliderConfigs, validateTriggerReferences));

            return messages;
        }

        public static bool IsConfigValid(IReadOnlyList<ValidationMessage> messages)
        {
            return !messages.Any(message => message.Severity == ValidationSeverity.Error);
        }

        private static List<ValidationMessage> ValidateSlider(SliderConfig slider)
        {
            List<ValidationMessage> messages = new();

            string displayName = string.IsNullOrWhiteSpace(slider.Name) ? "Unnamed Slider" : slider.Name;

            if (string.IsNullOrWhiteSpace(slider.Name))
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Slider name cannot be empty."));
            }

            if (slider.Min >= slider.Max)
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Minimum must be less than maximum."));
            }
            else if (slider.Step >= (slider.Max - slider.Min))
            {
                messages.Add(new(ValidationSeverity.Warning, $"{displayName}: Step matches or exceeds the slider's entire range."));
            }

            if (slider.DefaultValue < slider.Min || slider.DefaultValue > slider.Max)
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Default must be between bounds."));
            }

            if (slider.Step <= 0)
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Step can't be zero or negative."));
            }

            return messages;
        }

        private static List<ValidationMessage> ValidateToggle(ToggleConfig toggle)
        {
            List<ValidationMessage> messages = new();

            string displayName = string.IsNullOrWhiteSpace(toggle.Name) ? "Unnamed Toggle" : toggle.Name;

            if (string.IsNullOrWhiteSpace(toggle.Name))
            {
                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Toggle name cannot be empty."));
            }

            return messages;
        }

        private static List<ValidationMessage> ValidateTriggers(
            Dictionary<string, List<TriggerAction>> triggerConfig,
            Dictionary<string, ParameterType> parameterTypes,
            Dictionary<string, SliderConfig> sliderConfigs,
            bool validateTriggerReferences = true)
        {
            List<ValidationMessage> messages = new();
            HashSet<string> triggerNames = new(StringComparer.OrdinalIgnoreCase);

            foreach (var trigger in triggerConfig)
            {
                string displayName = string.IsNullOrWhiteSpace(trigger.Key) ? "Unnamed Keyword" : trigger.Key;

                if (string.IsNullOrWhiteSpace(trigger.Key))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword cannot be empty."));
                }
                else if (!triggerNames.Add(trigger.Key))
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword already exists."));
                }

                if (trigger.Value == null || trigger.Value.Count == 0)
                {
                    messages.Add(new(ValidationSeverity.Error, $"{displayName}: Keyword has no associated action."));
                    continue;
                }

                foreach (var action in trigger.Value)
                {
                    if (string.IsNullOrWhiteSpace(action.Target))
                    {
                        messages.Add(new(ValidationSeverity.Error, $"{displayName}: Action target cannot be empty."));
                    }
                    else if (validateTriggerReferences)
                    {
                        if (!parameterTypes.TryGetValue(action.Target, out ParameterType targetType))
                        {
                            messages.Add(new(ValidationSeverity.Error, $"{displayName}: Target {action.Target} does not exist."));
                        }
                        else if (!IsActionCompatible(action.Action, targetType))
                        {
                            messages.Add(new(ValidationSeverity.Error, $"{displayName}: {action.Action} is incompatible with {action.Target} ({targetType})."));
                        }
                    }

                    if ((action.Action is AvatarAction.BoolEnable or AvatarAction.BoolDisable or AvatarAction.BoolToggle or AvatarAction.Reset)
                        && (action.Step.HasValue || action.Limit.HasValue))
                    {
                        messages.Add(new(ValidationSeverity.Warning, $"{displayName}: {action.Action} ignores Step and Limit."));
                    }
                    else
                    {
                        if (action.Step.HasValue && action.Step <= 0)
                        {
                            messages.Add(new(ValidationSeverity.Error, $"{displayName}: Step can't be zero or negative ({action.Step})."));
                        }

                        if (validateTriggerReferences
                            && action.Limit.HasValue
                            && !string.IsNullOrWhiteSpace(action.Target)
                            && sliderConfigs.TryGetValue(action.Target, out SliderConfig? slider))
                        {
                            if (action.Limit.Value < slider.Min || action.Limit.Value > slider.Max)
                            {
                                messages.Add(new(ValidationSeverity.Error, $"{displayName}: Limit {action.Limit.Value} for {action.Target} must be between {slider.Min} and {slider.Max}."));
                            }
                        }
                    }
                }
            }

            return messages;
        }

        private static bool IsActionCompatible(AvatarAction action, ParameterType targetType)
        {
            switch (action)
            {
                case AvatarAction.FloatIncrease:
                case AvatarAction.FloatDecrease:
                    return targetType == ParameterType.Slider;

                case AvatarAction.BoolToggle:
                case AvatarAction.BoolEnable:
                case AvatarAction.BoolDisable:
                    return targetType == ParameterType.Toggle;

                case AvatarAction.Reset:
                    return true;

                default:
                    return false;
            }
        }
    }
}
