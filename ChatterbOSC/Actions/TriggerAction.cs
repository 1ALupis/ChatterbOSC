using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Actions
{
    public class TriggerAction
    {
        public AvatarAction Action { get; }
        public string Target { get; }
        public float? Step { get; }
        public float? Limit { get; }

        public TriggerAction(AvatarAction action, string target, float? step = null, float? limit = null)
        {
            Action = action;
            Target = target;
            Step = step;
            Limit = limit;
        }
    }
}
