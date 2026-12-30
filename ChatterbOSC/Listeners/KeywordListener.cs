using ChatterbOSC.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Listeners
{
    public class KeywordListener
    {
        private readonly InputSettings _settings;

        public event Func<KeywordReceivedEventArgs, Task>? KeywordReceived;

        public KeywordListener(InputSettings settings)
        {
            _settings = settings;
        }

        public async Task SimulateKeywordAsync(string keyword, string source)
        {
            if (!_settings.KeywordDetectionEnabled) return;
            if (string.IsNullOrWhiteSpace(keyword)) return;
            if (KeywordReceived == null) return;

            List<Task> list = new();

            KeywordReceivedEventArgs eventArgs = new(keyword.Trim(), source);

            foreach (Func<KeywordReceivedEventArgs, Task> subscriber in KeywordReceived.GetInvocationList())
            {
                list.Add(subscriber.Invoke(eventArgs));
            }

            await Task.WhenAll(list);
        }
    }
}
