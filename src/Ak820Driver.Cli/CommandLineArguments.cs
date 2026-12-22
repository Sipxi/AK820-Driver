namespace Ak820Driver.Cli;

/// <summary>Splits the command line into a command name, positional arguments, flags and valued options.</summary>
internal sealed class CommandLineArguments
{
    private static readonly HashSet<string> ValuedOptions = new(StringComparer.Ordinal)
    {
        "--color", "--brightness", "--speed", "--hold", "--step-ms", "--keys", "--fps", "--seconds", "--effect", "--sensitivity", "--time", "--key", "--to", "--slot", "--macro", "--mode", "--count",
    };

    private CommandLineArguments(string commandName, string[] positionals, HashSet<string> flags, Dictionary<string, string> values)
    {
        CommandName = commandName;
        Positionals = positionals;
        Flags = flags;
        Values = values;
    }

    public string CommandName { get; }

    public IReadOnlyList<string> Positionals { get; }

    public IReadOnlySet<string> Flags { get; }

    public IReadOnlyDictionary<string, string> Values { get; }

    /// <summary>Whether no flag or valued option outside the given set was passed.</summary>
    public bool UsesOnly(params string[] allowedOptions) =>
        Flags.Concat(Values.Keys).All(option => allowedOptions.Contains(option, StringComparer.Ordinal));

    /// <summary>Parses the arguments; returns null when a valued option has no value.</summary>
    public static CommandLineArguments? Parse(IReadOnlyList<string> args)
    {
        var positionals = new List<string>();
        var flags = new HashSet<string>(StringComparer.Ordinal);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var index = 1; index < args.Count; index++)
        {
            var argument = args[index];
            if (ValuedOptions.Contains(argument))
            {
                if (index + 1 >= args.Count)
                {
                    return null;
                }

                values[argument] = args[++index];
            }
            else if (argument.StartsWith("--", StringComparison.Ordinal))
            {
                flags.Add(argument);
            }
            else
            {
                positionals.Add(argument);
            }
        }

        return new CommandLineArguments(args.Count > 0 ? args[0] : string.Empty, [.. positionals], flags, values);
    }
}
