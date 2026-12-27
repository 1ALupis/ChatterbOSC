using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Configuration
{
    public class AppSettings
    {
        public string? LastProfile { get; set; }
        public bool RestoreLastProfile { get; set; } = true;
    }
}
