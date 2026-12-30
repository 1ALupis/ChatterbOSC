using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Listeners
{
    public class KeywordReceivedEventArgs : EventArgs
    {
        public string Keyword { get; }
        public string Source { get; }
        public DateTime Timestamp { get; }

        public KeywordReceivedEventArgs(string keyword, string source)
        {
            Keyword = keyword;
            Source = source;
            Timestamp = DateTime.UtcNow;
           
        }
    }
}
