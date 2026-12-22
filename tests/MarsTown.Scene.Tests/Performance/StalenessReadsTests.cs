using System.Collections;

namespace MarsTown.Scene.Tests.Performance;

/// <summary>S15: a scene reads the warnings a fixed number of times, not once more for every building.</summary>
public sealed class StalenessReadsTests
{
    [Fact]
    public void Building_a_scene_reads_the_warnings_as_often_for_twenty_features_as_for_two()
    {
        Assert.Equal(WarningReads(2), WarningReads(20));
    }

    private static int WarningReads(int features)
    {
        var warnings = new CountingList<WarningView>([new WarningView("status-out-of-step", "001-f", "x"), new WarningView("other", null, "y")]);
        var view = new ColonyView(1, [.. Enumerable.Range(1, features).Select(Feature)], [], warnings, [], null);
        SceneBuilder.Build(view, []);
        return warnings.Reads;
    }

    private static FeatureView Feature(int n) => new($"{n:000}-f", n, "f", "Planned", true, "solid", 1, 1, false, 0.5);

    /// <summary>A list that counts how often it is enumerated or indexed.</summary>
    private sealed class CountingList<T>(IReadOnlyList<T> items) : IReadOnlyList<T>
    {
        public int Reads { get; private set; }

        public int Count => items.Count;

        public T this[int index]
        {
            get
            {
                Reads++;
                return items[index];
            }
        }

        public IEnumerator<T> GetEnumerator()
        {
            Reads++;
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
