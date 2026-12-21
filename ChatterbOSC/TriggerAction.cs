using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC
{
    public class TriggerAction
    {
        public AvatarAction Action { get; }
        public string Target { get; }

        public TriggerAction(AvatarAction action, string target)
        {
            Action = action;
            Target = target;
        }
    }
}
