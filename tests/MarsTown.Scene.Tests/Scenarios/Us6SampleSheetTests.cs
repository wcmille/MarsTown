using MarsTown.Colony.Registry;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 004 User Story 6: approve the look with the sample sheet (FR-012, SC-004).</summary>
public class Us6SampleSheetTests
{
    [Fact]
    public void Sc1_the_sheet_draws_and_labels_every_kind_of_the_model_that_this_feature_draws()
    {
        var sheet = SampleSheet.Build(ObjectKinds.All);

        Assert.Equal(new HashSet<string> { "building", "house", "agent", "colony-center", "data-core" }, SampleSheet.DrawnKinds.ToHashSet());
        foreach (var kind in ObjectKinds.All.Where(k => SampleSheet.DrawnKinds.Contains(k)))
        {
            Assert.Contains(sheet.Primitives, p => p.Kind == kind && p.Part != "sheet_caption");
            Assert.Contains(sheet.Primitives.OfType<TextPrimitive>(), t => t.Part == "sheet_caption" && t.Text == kind);
        }
    }

    [Fact]
    public void Sc1_the_sheet_shows_the_building_stages_and_the_parts_of_drawings()
    {
        var captions = SampleSheet.Build(ObjectKinds.All).Primitives.OfType<TextPrimitive>().Where(t => t.Part == "sheet_caption").Select(t => t.Text).ToList();

        Assert.Superset(
            new HashSet<string> { "building: no tasks", "building: in progress", "building: done", "progress bar", "stale mark", "cutaway" },
            captions.ToHashSet());
    }

    [Fact]
    public void Sc2_every_kind_of_the_model_has_a_drawing_or_belongs_to_a_later_feature()
    {
        Assert.Empty(SampleSheet.MissingDrawings(ObjectKinds.All));
    }

    [Fact]
    public void Sc2_a_new_kind_without_a_drawing_is_named_and_drawn_as_a_gray_box_with_its_name()
    {
        Assert.Equal(["unicorn"], SampleSheet.MissingDrawings(["building", "unicorn", "alien"]));

        var sheet = SampleSheet.Build(["building", "unicorn"]);
        Assert.Contains(sheet.Primitives.OfType<PolygonPrimitive>(), p => p.Kind == "unicorn" && p.Part == "placeholder");
        Assert.Contains(sheet.Primitives.OfType<TextPrimitive>(), t => t.Part == "sheet_caption" && t.Text == "unicorn");
    }

    [Fact]
    public void Kinds_drawn_by_later_features_are_not_on_the_sheet()
    {
        Assert.DoesNotContain(SampleSheet.Build(ObjectKinds.All).Primitives, p => p.Kind is "alien" or "trash-item" or "greenhouse" or "beacon");
    }

    [Fact]
    public void The_sheet_is_the_same_every_time()
    {
        Assert.Equal(SampleSheet.Build(ObjectKinds.All), SampleSheet.Build(ObjectKinds.All));
    }
}
