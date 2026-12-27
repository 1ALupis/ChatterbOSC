using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Parameters;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Runtime
{
    public class AvatarRuntime
    {
        private Dictionary<string, IAvatarParameter> _parameters = new(StringComparer.Ordinal);
        private Dictionary<string, IReadOnlyList<TriggerAction>> _triggers = new(StringComparer.OrdinalIgnoreCase);
        private int _triggerCount = 0;

        public int TriggerCount => _triggerCount;
        public IReadOnlyDictionary<string, IAvatarParameter> Parameters => _parameters;
        public IReadOnlyDictionary<string, IReadOnlyList<TriggerAction>> Triggers => _triggers;

        public ActionResult ExecuteAction(TriggerAction triggerAction)
        {
            if (!_parameters.TryGetValue(triggerAction.Target, out IAvatarParameter? parameter))
            {
                return ActionResult.Failed;
            }
            switch (triggerAction.Action)
            {
                case AvatarAction.FloatIncrease:
                    if (parameter is SliderParameter floatUp)
                    {
                        return floatUp.Increase(triggerAction.Step, triggerAction.Limit);
                    }

                    return ActionResult.Failed;

                case AvatarAction.FloatDecrease:
                    if (parameter is SliderParameter floatDown)
                    {
                        return floatDown.Decrease(triggerAction.Step, triggerAction.Limit);
                    }

                    return ActionResult.Failed;

                case AvatarAction.BoolToggle:
                    if (parameter is ToggleParameter boolToggle)
                    {
                        return boolToggle.Toggle();
                    }
                    return ActionResult.Failed;

                case AvatarAction.BoolEnable:
                    if (parameter is ToggleParameter boolOn)
                    {
                        return boolOn.Enable();
                    }
                    return ActionResult.Failed;

                case AvatarAction.BoolDisable:
                    if (parameter is ToggleParameter boolOff)
                    {
                        return boolOff.Disable();
                    }
                    return ActionResult.Failed;

                case AvatarAction.Reset:
                    return parameter.Reset();

                default:
                    return ActionResult.Failed;
            }
        }

        public List<(TriggerAction Action, ActionResult Result)> ExecuteTrigger(IReadOnlyList<TriggerAction> actions)
        {
            List<(TriggerAction Action, ActionResult Result)> results = new();

            foreach (var action in actions)
            {
                results.Add((action, ExecuteAction(action)));
            }
            _triggerCount++;

            return results;
        }

        public void ApplyConfig(AvatarConfig config)
        {
            var parameters = CreateRuntimeParameters(config);
            var triggers = CreateRuntimeTriggers(config);

            _triggers = triggers;
            _parameters = parameters;

            return;
        }

        public void Reset()
        {
            _triggerCount = 0;
            foreach (var parameter in _parameters.Values)
            {
                parameter.Reset();
            }
        }

        private static SliderParameter CreateSliderParameter(SliderConfig config)
        {
            return new SliderParameter(
                config.Name,
                config.DefaultValue ?? config.Min,
                config.Step,
                config.Min,
                config.Max,
                config.Format
               );
        }

        private static ToggleParameter CreateToggleParameter(ToggleConfig config)
        {
            return new ToggleParameter(
                config.Name,
                config.DefaultValue ?? false
            );
        }

        private static Dictionary<string, IAvatarParameter> CreateRuntimeParameters(AvatarConfig config)
        {
            Dictionary<string, IAvatarParameter> runtimeParameters = new(StringComparer.Ordinal);

            foreach (SliderConfig slider in config.Sliders)
            {
                var newSlider = CreateSliderParameter(slider);
                runtimeParameters.Add(newSlider.Name, newSlider);
            }

            foreach (ToggleConfig toggle in config.Toggles)
            {
                var newToggle = CreateToggleParameter(toggle);
                runtimeParameters.Add(newToggle.Name, newToggle);
            }

            return runtimeParameters;
        }

        private static Dictionary<string, IReadOnlyList<TriggerAction>> CreateRuntimeTriggers(AvatarConfig config)
        {
            Dictionary<string, IReadOnlyList<TriggerAction>> runtimeTriggers = new(StringComparer.OrdinalIgnoreCase);

            foreach (var trigger in config.Triggers)
            {
                runtimeTriggers.Add(trigger.Key, trigger.Value.ToList());
            }

            return runtimeTriggers;
        }
    }
}
