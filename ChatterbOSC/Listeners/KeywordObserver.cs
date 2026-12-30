using System;
using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Text;

namespace ChatterbOSC.Listeners
{
    public class KeywordObserver : IDisposable
    {
        public string Name { get; }
        private readonly KeywordListener _listener;
        public bool IsDisposed { get; private set; }
        
        public KeywordObserver(string name, KeywordListener listener)
        {
            Name = name;
            _listener = listener;
            listener.KeywordReceived += OnKeywordReceived;
        }

        public async Task OnKeywordReceived(KeywordReceivedEventArgs e)
        {
            try
            {
                await ProcessKeywordAsync(e);
            }
            catch (IOException err)
            {
                Console.WriteLine(err.Message);
            }
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                Console.WriteLine($"[DEBUG] {Name} is already disposed dipshit");
                return;
            }
            _listener.KeywordReceived -= OnKeywordReceived;
            IsDisposed = true;
            
            Console.WriteLine($"{Name} disposed");
        }

        private async Task ProcessKeywordAsync(KeywordReceivedEventArgs e)
        {
            Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss.fff}] {Name} received {e.Keyword} from {e.Source}");
            await Task.Delay(2000);

            if (e.Keyword == "Beans") throw new IOException($"[{DateTime.UtcNow:HH:mm:ss.fff}] screw your beans");

            Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss.fff}] {Name} finished processing {e.Keyword}");
        }
    }
}
