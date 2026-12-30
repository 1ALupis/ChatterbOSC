using System;
using System.Collections.Generic;
using System.Text;
using ChatterbOSC.Configuration;

namespace ChatterbOSC.Tests
{
    public class InputSettingsTests
    {
        [Fact]
        public void GlobalKeywordDetection_AvatarOverrideActive_DoesNotRaiseEvent()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true,
                AvatarKeywordDetection = true
            };
            int events = 0;

            settings.KeywordDetectionChanged += enabled => events++;

            settings.GlobalKeywordDetection = false;

            Assert.Equal(0, events);
            Assert.True(settings.KeywordDetectionEnabled);
        }

        [Fact]
        public void AvatarKeywordDetection_OverrideRemoved_RaisesEvent()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = false,
                AvatarKeywordDetection = true
            };
            int events = 0;
            bool? receivedValue = null;

            settings.KeywordDetectionChanged += enabled => { events++; receivedValue = enabled; };
            settings.AvatarKeywordDetection = null;

            Assert.Equal(1, events);
            Assert.False(receivedValue);
            Assert.False(settings.KeywordDetectionEnabled);
        }

        [Fact]
        public void GlobalGestureDetection_AvatarOverrideActive_DoesNotRaiseEvent()
        {
            InputSettings settings = new()
            {
                GlobalGestureDetection = true,
                AvatarGestureDetection = true
            };
            int events = 0;

            settings.GestureDetectionChanged += enabled => events++;

            settings.GlobalGestureDetection = false;

            Assert.Equal(0, events);
            Assert.True(settings.GestureDetectionEnabled);
        }

        [Fact]
        public void AvatarGestureDetection_OverrideRemoved_RaisesEvent()
        {
            InputSettings settings = new()
            {
                GlobalGestureDetection = false,
                AvatarGestureDetection = true
            };
            int events = 0;
            bool? receivedValue = null;

            settings.GestureDetectionChanged += enabled => { events++; receivedValue = enabled; };
            settings.AvatarGestureDetection = null;

            Assert.Equal(1, events);
            Assert.False(receivedValue);
            Assert.False(settings.GestureDetectionEnabled);
        }
    }
}
