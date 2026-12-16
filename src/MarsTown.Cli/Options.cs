using MarsTown.Store;

namespace MarsTown.Cli;

/// <summary>Hand-parsed options: <c>--name value</c> for value options, <c>--name</c> for flags (research R8).</summary>
internal sealed class Options
{
    private readonly Dictionary<string, string> values = new(StringComparer.Ordinal);
    private readonly HashSet<string> flags = new(StringComparer.Ordinal);

    public static Options Parse(IEnumerable<string> args, IReadOnlyCollection<string> valueOptions, IReadOnlyCollection<string> flagOptions)
    {
        var options = new Options();
        using var arg = args.GetEnumerator();
        while (arg.MoveNext())
        {
            var name = arg.Current;
            if (flagOptions.Contains(name))
            {
                options.flags.Add(name);
            }
            else if (valueOptions.Contains(name))
            {
                if (!arg.MoveNext())
                {
                    throw new StoreException($"option '{name}' needs a value");
                }

                if (!options.values.TryAdd(name, arg.Current))
                {
                    throw new StoreException($"option '{name}' is given twice");
                }
            }
            else
            {
                throw new StoreException($"unknown argument '{name}'");
            }
        }

        return options;
    }

    public string? Value(string name) => values.GetValueOrDefault(name);

    public bool Has(string name) => flags.Contains(name) || values.ContainsKey(name);
}
