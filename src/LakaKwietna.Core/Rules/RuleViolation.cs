using System;

namespace LakaKwietna.Core.Rules
{
    public sealed class RuleViolation
    {
        public RuleViolation(string code, string ruleId, string message)
        {
            Code = code;
            RuleId = ruleId;
            Message = message;
        }

        public string Code { get; }

        public string RuleId { get; }

        public string Message { get; }

        public override string ToString() => $"{RuleId} {Code}: {Message}";
    }

    public sealed class RuleViolationException : InvalidOperationException
    {
        public RuleViolationException(RuleViolation violation)
            : base(violation.ToString())
        {
            Violation = violation;
        }

        public RuleViolation Violation { get; }

        public static void ThrowIf(RuleViolation? violation)
        {
            if (violation != null)
            {
                throw new RuleViolationException(violation);
            }
        }
    }
}
