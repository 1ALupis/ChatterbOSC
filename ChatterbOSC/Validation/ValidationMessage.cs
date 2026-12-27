using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Validation
{
    public class ValidationMessage
    {
        public ValidationSeverity Severity { get; }
        public string Message { get; }

        public ValidationMessage(ValidationSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }
    }
}
