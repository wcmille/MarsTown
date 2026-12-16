using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US1: features, their status, stage and counts (FR-003, FR-004).</summary>
public sealed class Us1FeaturesTests
{
    [Fact]
    public void Draft_and_Planned_specs_give_two_buildings_in_number_order() =>
        ScenarioRunner.Run("us1-status-and-order");

    [Fact]
    public void Stage_and_counts_follow_the_artifacts_and_the_task_lines() =>
        ScenarioRunner.Run("us1-stages");

    [Fact]
    public void Missing_or_odd_status_numbers_and_spec_files_give_warnings_and_name_order() =>
        ScenarioRunner.Run("us1-status-edges");
}
