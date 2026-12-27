using ChatterbOSC.Actions;
using ChatterbOSC.Configuration;
using ChatterbOSC.Parameters;
using ChatterbOSC.Runtime;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ChatterbOSC.Tests
{
    public class AvatarRuntimeTests
    {
        [Fact]
        public void ApplyConfig_ValidConfig_CreatesRuntimeParameters()
        {
            AvatarRuntime runtime = new();
            AvatarConfig config = new()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        DefaultValue = 0.5f
                    }
                ],
                Toggles =
                [
                    new()
                    {
                        Name = "Wings",
                        DefaultValue = false
                    }
                ]
            };

            runtime.ApplyConfig(config);

            Assert.Equal(2, runtime.Parameters.Count);
            Assert.Contains("MuscleMass", runtime.Parameters.Keys);
            Assert.Contains("Wings", runtime.Parameters.Keys);

            var slider = Assert.IsType<SliderParameter>(runtime.Parameters["MuscleMass"]);
            var toggle = Assert.IsType<ToggleParameter>(runtime.Parameters["Wings"]);
            Assert.Equal(0.5f, slider.DefaultValue);
            Assert.Equal(0.5f, slider.Value);
            Assert.False(toggle.DefaultValue);
            Assert.False(toggle.Value);
        }

        [Fact]
        public void ExecuteTrigger_ValidAction_IncreasesSlider()
        {
            AvatarRuntime runtime = new();
            AvatarConfig config = new()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        DefaultValue = 0.5f,
                        Step = 0.1f
                    }
                ],
                Triggers = new()
                {
                    { "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")] }
                }
            };
            runtime.ApplyConfig(config);

            var results = runtime.ExecuteTrigger(runtime.Triggers["stronger"]);

            var execution = Assert.Single(results);
            Assert.Equal(ActionResult.Success, execution.Result);
            var slider = Assert.IsType<SliderParameter>(runtime.Parameters["MuscleMass"]);
            Assert.Equal(0.6f, slider.Value);
            Assert.Equal(1, runtime.TriggerCount);
        }

        [Fact]
        public void ExecuteTrigger_SliderAtMaximum_ReturnsSkipped()
        {
            AvatarRuntime runtime = new();
            AvatarConfig config = new()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        DefaultValue = 1f,
                        Step = 0.1f,
                        Max = 1f
                    }
                ],
                Triggers = new()
                {
                    { "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")] }
                }
            };
            runtime.ApplyConfig(config);

            var results = runtime.ExecuteTrigger(runtime.Triggers["stronger"]);

            var execution = Assert.Single(results);
            Assert.Equal(ActionResult.Skipped, execution.Result);
            var slider = Assert.IsType<SliderParameter>(runtime.Parameters["MuscleMass"]);
            Assert.Equal(1f, slider.Value);
            Assert.Equal(1, runtime.TriggerCount);
        }

        [Fact]
        public void ExecuteTrigger_MissingTarget_ReturnsFailed()
        {
            AvatarRuntime runtime = new();
            AvatarConfig config = new()
            {
                Triggers = new()
                {
                    { "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")] }
                }
            };
            runtime.ApplyConfig(config);

            var results = runtime.ExecuteTrigger(runtime.Triggers["stronger"]);

            var execution = Assert.Single(results);
            Assert.Equal(ActionResult.Failed, execution.Result);
            Assert.Empty(runtime.Parameters);
            Assert.Equal(1, runtime.TriggerCount);
        }

        [Fact]
        public void ExecuteTrigger_MultipleActions_ExecutesEachOnce()
        {
            AvatarRuntime runtime = new();
            runtime.ApplyConfig(CreatePowerfulConfig());

            var results = runtime.ExecuteTrigger(runtime.Triggers["powerful"]);

            Assert.Equal(3, results.Count);
            Assert.All(results, execution => Assert.Equal(ActionResult.Success, execution.Result));
            var muscle = Assert.IsType<SliderParameter>(runtime.Parameters["MuscleMass"]);
            Assert.Equal(0.6f, muscle.Value);
            var height = Assert.IsType<SliderParameter>(runtime.Parameters["AvatarHeight"]);
            Assert.Equal(1.9f, height.Value, 3);
            var wings = Assert.IsType<ToggleParameter>(runtime.Parameters["Wings"]);
            Assert.True(wings.Value);
            Assert.Equal(1, runtime.TriggerCount);
        }

        [Fact]
        public void Reset_ModifiedRuntime_RestoresDefaults()
        {
            AvatarRuntime runtime = new();
            runtime.ApplyConfig(CreatePowerfulConfig());
            runtime.ExecuteTrigger(runtime.Triggers["powerful"]);

            runtime.Reset();

            var muscle = Assert.IsType<SliderParameter>(runtime.Parameters["MuscleMass"]);
            Assert.Equal(0.5f, muscle.Value);
            var height = Assert.IsType<SliderParameter>(runtime.Parameters["AvatarHeight"]);
            Assert.Equal(1.8f, height.Value, 3);
            var wings = Assert.IsType<ToggleParameter>(runtime.Parameters["Wings"]);
            Assert.False(wings.Value);
            Assert.Equal(0, runtime.TriggerCount);
            Assert.Single(runtime.Triggers);
        }

        private static AvatarConfig CreatePowerfulConfig()
        {
            return new AvatarConfig()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        DefaultValue = 0.5f,
                        Step = 0.1f
                    },
                    new()
                    {
                        Name = "AvatarHeight",
                        DefaultValue = 1.8f,
                        Step = 0.1f,
                        Max = 5f
                    }
                ],
                Toggles =
                [
                    new()
                    {
                        Name = "Wings",
                        DefaultValue = false
                    }
                ],
                Triggers = new()
                {
                    { "powerful", [
                        new(AvatarAction.FloatIncrease, "MuscleMass"),
                        new(AvatarAction.FloatIncrease, "AvatarHeight"),
                        new(AvatarAction.BoolEnable, "Wings")
                        ] }
                }
            };
        }
    }
}
