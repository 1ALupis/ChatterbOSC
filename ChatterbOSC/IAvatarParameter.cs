using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC
{
    public interface IAvatarParameter
    {
        string Name { get; }

        ActionResult Reset();

        string GetFormattedValue();
    }
}
