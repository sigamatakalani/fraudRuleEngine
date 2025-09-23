namespace fraudRuleEngineService.Models
{
    public class FraudRuleConfiguration
    {
        public List<FraudRule> Rules { get; set; } = new();
    }

    public class FraudRule
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public FraudRiskLevel RiskLevel { get; set; }
        public List<RuleCondition> Conditions { get; set; } = new();
        public int Priority { get; set; } = 1;
    }

    public class RuleCondition
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Field { get; set; } = string.Empty;
        public ComparisonOperator Operator { get; set; }
        public object Value { get; set; } = null!;
        public LogicalOperator? LogicalOperator { get; set; }
    }

    public enum ComparisonOperator
    {
        Equals,
        NotEquals,
        GreaterThan,
        LessThan,
        GreaterThanOrEqual,
        LessThanOrEqual,
        Contains,
        NotContains,
        In,
        NotIn
    }

    public enum LogicalOperator
    {
        And,
        Or
    }
}