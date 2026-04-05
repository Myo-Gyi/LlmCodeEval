namespace LlmCodeEval.Tests.TestInfrastructure;

/// <summary>
/// Custom Trait attribute to mark tests with their scenario ID.
/// Used by the orchestrator to filter tests: --filter "Scenario=S01_UserRegistration"
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class ScenarioAttribute : Attribute, Xunit.Sdk.ITraitAttribute
{
    public string ScenarioId { get; }

    public ScenarioAttribute(string scenarioId)
    {
        ScenarioId = scenarioId;
    }
}

/// <summary>
/// Discovers the Scenario trait from ScenarioAttribute for xUnit.
/// </summary>
public class ScenarioTraitDiscoverer : Xunit.Sdk.ITraitDiscoverer
{
    public IEnumerable<KeyValuePair<string, string>> GetTraits(Xunit.Abstractions.IAttributeInfo traitAttribute)
    {
        var scenarioId = traitAttribute.GetNamedArgument<string>("ScenarioId");
        if (!string.IsNullOrEmpty(scenarioId))
        {
            yield return new KeyValuePair<string, string>("Scenario", scenarioId);
        }
    }
}
