using ChatterbOSC.Actions;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Parameters
{
    public interface IAvatarParameter
    {
        string Name { get; }

        ActionResult Reset();

        string GetFormattedValue();
    }
}
