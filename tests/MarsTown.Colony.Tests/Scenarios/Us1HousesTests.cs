using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US1 sc.3: one house per agent definition file (research R4).</summary>
public sealed class Us1HousesTests
{
    [Fact]
    public void Agent_files_give_houses_naming_agent_and_workplace_types_and_report_missing_lines() =>
        ScenarioRunner.Run("us1-houses");
}
