using ChatterbOSC.Configuration;
using ChatterbOSC.Listeners;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Text;

namespace ChatterbOSC.Tests
{
    public class KeywordListenerTests
    {
        [Fact]
        public async Task SimulateKeywordAsync_DetectionDisabled_DoesNotRaiseEvent()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = false
            };
            KeywordListener listener = new(settings);
            bool received = false;
            listener.KeywordReceived += _ => { received = true; return Task.CompletedTask; };

            await listener.SimulateKeywordAsync("Beans", "Console");

            Assert.False(received);
        }

        [Fact]
        public async Task SimulateKeywordAsync_WhitespaceAroundKeyword_TrimsKeyword()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true
            };
            KeywordListener listener = new(settings);
            string? receivedKeyword = null;
            listener.KeywordReceived += e => { receivedKeyword = e.Keyword; return Task.CompletedTask; };

            await listener.SimulateKeywordAsync("  Beans    ", "Console");

            Assert.Equal("Beans", receivedKeyword);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("     ")]
        [InlineData("\t")]
        [InlineData("\n")]
        public async Task SimulateKeywordAsync_InvalidKeyword_DoesNotRaiseEvent(string keyword)
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true
            };
            KeywordListener listener = new(settings);
            bool received = false;
            listener.KeywordReceived += _ => { received = true; return Task.CompletedTask; };

            await listener.SimulateKeywordAsync(keyword, "Console");

            Assert.False(received);
        }

        [Fact]
        public async Task SimulateKeywordAsync_MultipleSubscribers_InvokesEachOnce()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true
            };
            KeywordListener listener = new(settings);
            int counter1 = 0;
            int counter2 = 0;

            listener.KeywordReceived += _ => { counter1++ ; return Task.CompletedTask; };
            listener.KeywordReceived += _ => { counter2++ ; return Task.CompletedTask; };

            await listener.SimulateKeywordAsync("Beans", "Console");

            Assert.Equal(1, counter1);
            Assert.Equal(1, counter2);

        }

        [Fact]
        public async Task SimulateKeywordAsync_UnsubscribedHandler_DoesNotReceiveFurtherEvents()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true
            };
            KeywordListener listener = new(settings);
            int counter = 0;

            Func<KeywordReceivedEventArgs, Task> handler = e => { counter++; return Task.CompletedTask; };
            listener.KeywordReceived += handler;

            await listener.SimulateKeywordAsync("Beans", "Console");
            listener.KeywordReceived -= handler;
            await listener.SimulateKeywordAsync("Greens", "Console");

            Assert.Equal(1, counter);
        }

        [Fact]
        public async Task SimulateKeywordAsync_SubscriberFails_PropagatesException()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true
            };
            KeywordListener listener = new(settings);

            listener.KeywordReceived += _ => Task.FromException(new IOException("oh shit!!"));

            await Assert.ThrowsAsync<IOException>( () => listener.SimulateKeywordAsync("Beans", "Console"));
        }

        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]
        [InlineData(true, null, true)]
        [InlineData(false, true, true)]
        [InlineData(false, false, false)]
        [InlineData(false, null, false)]
        public async Task SimulateKeywordAsync_DetectionPreferences_ReturnsExpectedBehavior(bool global, bool? avatar, bool expected)
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = global,
                AvatarKeywordDetection = avatar
            };
            KeywordListener listener = new(settings);
            bool invoked = false;

            listener.KeywordReceived += _ => { invoked = true; return Task.CompletedTask; };

            await listener.SimulateKeywordAsync("Beans", "Console");

            Assert.Equal(expected, invoked);
        }

        [Fact]
        public async Task SimulateKeywordsAsync_SettingsChanged_UsesUpdatedPreferences()
        {
            InputSettings settings = new()
            {
                GlobalKeywordDetection = true,
            };
            KeywordListener listener = new(settings);
            List<string> list = new();

            listener.KeywordReceived += e => { list.Add(e.Keyword); return Task.CompletedTask; };

            await listener.SimulateKeywordAsync("Beans", "Console");
            settings.GlobalKeywordDetection = false;
            await listener.SimulateKeywordAsync("Greens", "Console");
            settings.AvatarKeywordDetection = true;
            await listener.SimulateKeywordAsync("Potatoes", "Console");
            settings.AvatarKeywordDetection = null;
            await listener.SimulateKeywordAsync("Tomatoes", "Console");

            Assert.Equal(new[] { "Beans", "Potatoes" }, list);
        }
    }
}
