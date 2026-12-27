using ChatterbOSC.Configuration;
using ChatterbOSC.Actions;
using System;
using System.Collections.Generic;
using System.Text;
using ChatterbOSC.Validation;

namespace ChatterbOSC.Tests
{
    public class ConfigValidatorTests
    {
        [Fact]
        public void ValidateAvatarConfig_ValidConfig_ReturnsNoErrors()
        {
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
                    { "stronger", [new(AvatarAction.FloatIncrease, "MuscleMass")] }
                }
            };

            var messages = ConfigValidator.ValidateAvatarConfig(config);

            Assert.True(ConfigValidator.IsConfigValid(messages));
            Assert.DoesNotContain(messages, message => message.Severity == ValidationSeverity.Error);
        }

        [Theory]
        [InlineData(1f, 0f, 0.5f, 0.1f)]
        [InlineData(1f, 1f, 1f, 0.1f)]
        [InlineData(0f, 1f, 1.5f, 0.1f)]
        [InlineData(0f, 1f, -0.5f, 0.1f)]
        [InlineData(0f, 1f, 0.5f, 0f)]
        [InlineData(0f, 1f, 0.5f, -0.1f)]
        public void ValidateAvatarConfig_InvalidSlider_ReturnsErrors(float min, float max, float defaultValue, float step)
        {
            AvatarConfig config = new()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        Min = min,
                        Max = max,
                        DefaultValue = defaultValue,
                        Step = step
                    }
                ]
            };
            var messages = ConfigValidator.ValidateAvatarConfig(config);

            Assert.False(ConfigValidator.IsConfigValid(messages));
            Assert.Contains(messages, message => message.Severity == ValidationSeverity.Error);
        }

        [Fact]
        public void ValidateAvatarConfig_ExcessiveStep_ReturnsWarning()
        {
            AvatarConfig config = new()
            {
                Sliders =
                [
                    new()
                    {
                        Name = "MuscleMass",
                        DefaultValue = 0.5f,
                        Step = 2f
                    }
                ]
            };
            var messages = ConfigValidator.ValidateAvatarConfig(config);

            Assert.True(ConfigValidator.IsConfigValid(messages));
            Assert.Contains(messages, message => message.Severity == ValidationSeverity.Warning);
            Assert.DoesNotContain(messages, message => message.Severity == ValidationSeverity.Error);
        }

        [Theory]
        [InlineData(AvatarAction.FloatIncrease, "MuscleMass", true)]
        [InlineData(AvatarAction.FloatDecrease, "MuscleMass", true)]
        [InlineData(AvatarAction.BoolToggle, "Wings", true)]
        [InlineData(AvatarAction.BoolEnable, "Wings", true)]
        [InlineData(AvatarAction.BoolDisable, "Wings", true)]
        [InlineData(AvatarAction.Reset, "MuscleMass", true)]
        [InlineData(AvatarAction.Reset, "Wings", true)]
        [InlineData(AvatarAction.FloatIncrease, "Wings", false)]
        [InlineData(AvatarAction.BoolToggle, "MuscleMass", false)]
        [InlineData(AvatarAction.FloatIncrease, "Bitch", false)]
        [InlineData(AvatarAction.BoolEnable, "", false)]
        public void ValidateAvatarConfig_ActionCompatibility_ReturnsExpectedResult(AvatarAction action, string target, bool expectedValid)
        {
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
                    { "test", [new(action, target)] }
                }
            };
            var messages = ConfigValidator.ValidateAvatarConfig(config);

            Assert.Equal(expectedValid, ConfigValidator.IsConfigValid(messages));
        }
    }
}
