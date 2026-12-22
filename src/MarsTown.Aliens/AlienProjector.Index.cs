namespace MarsTown.Aliens;

/// <summary>The fold's indexes of the aliens (D7): each lookup reads one bucket instead of walking every alien.</summary>
public static partial class AlienProjector
{
    /// <summary>The aliens by a key, each bucket in the order the aliens appeared; a lookup counts one visit.</summary>
    private sealed class Index<TKey>(FoldCost? cost)
        where TKey : notnull
    {
        private readonly Dictionary<TKey, Bucket> buckets = [];

        /// <summary>The bucket of <paramref name="key"/>, or null when no alien has it.</summary>
        public Bucket? this[TKey key]
        {
            get
            {
                cost?.Visit();
                return buckets.GetValueOrDefault(key);
            }
        }

        /// <summary>Adds <paramref name="alien"/> under <paramref name="key"/>, or removes it when <paramref name="add"/> is false.</summary>
        public void Update(TKey key, Builder alien, bool add)
        {
            if (add)
            {
                if (!buckets.TryGetValue(key, out var bucket))
                {
                    buckets[key] = bucket = new Bucket();
                }

                bucket.Add(alien);
            }
            else if (buckets.TryGetValue(key, out var bucket))
            {
                bucket.Remove(alien);
                if (bucket.IsEmpty)
                {
                    buckets.Remove(key);
                }
            }
        }
    }

    /// <summary>The aliens of one key in the order they appeared, with the open, the active and the dead ones apart.</summary>
    private sealed class Bucket
    {
        private static readonly Comparer<Builder> ByOrder = Comparer<Builder>.Create((a, b) => a.Order.CompareTo(b.Order));

        private readonly List<Builder> all = [];
        private readonly SortedSet<Builder> open = new(ByOrder);
        private readonly SortedSet<Builder> active = new(ByOrder);
        private readonly SortedSet<Builder> dead = new(ByOrder);

        public bool IsEmpty => all.Count == 0;

        /// <summary>The latest alien, whatever its state.</summary>
        public Builder? Last => all.Count > 0 ? all[^1] : null;

        public Builder? FirstOpen => open.Count > 0 ? open.Min : null;

        public Builder? FirstActive => active.Count > 0 ? active.Min : null;

        public Builder? LastDead => dead.Count > 0 ? dead.Max : null;

        /// <summary>The first open alien of <paramref name="key"/>; ids are unique, so this walks at most one.</summary>
        public Builder? FirstOpenIn(WorktreeKey key) => open.FirstOrDefault(a => a.Worktree == key);

        public void Add(Builder alien)
        {
            var at = all.BinarySearch(alien, ByOrder);
            all.Insert(at < 0 ? ~at : at, alien);
            SetOf(alien)?.Add(alien);
            if (alien.IsActive)
            {
                active.Add(alien);
            }
        }

        public void Remove(Builder alien)
        {
            all.RemoveAt(all.BinarySearch(alien, ByOrder));
            SetOf(alien)?.Remove(alien);
            active.Remove(alien);
        }

        private SortedSet<Builder>? SetOf(Builder alien) => alien.State switch
        {
            AlienState.Open => open,
            AlienState.Dead => dead,
            _ => null,
        };
    }
}
