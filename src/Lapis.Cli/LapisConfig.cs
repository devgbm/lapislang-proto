namespace Lapis.Cli;

/// <summary>
/// Project configuration loaded from a <c>lapis.toml</c> file found in the
/// input file's directory or one of its ancestors. Only the CTFE step
/// budget (spec §11) is read in this phase; later phases may extend this
/// with output paths and module resolution settings.
/// </summary>
public sealed record LapisConfig(int CtfeStepBudget)
{
    public const int DefaultCtfeStepBudget = 1_000_000;

    public static readonly LapisConfig Default = new(DefaultCtfeStepBudget);

    /// <summary>
    /// Searches <paramref name="startDirectory"/> and its ancestors for a
    /// <c>lapis.toml</c> file. Returns <see cref="Default"/> if none is found.
    /// </summary>
    public static LapisConfig Load(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "lapis.toml");
            if (File.Exists(candidate))
            {
                return Parse(File.ReadAllText(candidate));
            }
            dir = dir.Parent;
        }
        return Default;
    }

    /// <summary>
    /// Parses the minimal subset of TOML needed for v0.1: a top-level or
    /// <c>[ctfe]</c>-sectioned integer key <c>step_budget</c>. Unknown keys
    /// and sections are ignored.
    /// </summary>
    public static LapisConfig Parse(string text)
    {
        var stepBudget = DefaultCtfeStepBudget;
        var section = string.Empty;

        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripComment(rawLine).Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                continue;
            }

            var eq = line.IndexOf('=');
            if (eq < 0)
            {
                continue;
            }

            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();

            if (section is "ctfe" or "" && key == "step_budget" &&
                int.TryParse(value, out var parsed))
            {
                stepBudget = parsed;
            }
        }

        return new LapisConfig(stepBudget);
    }

    private static string StripComment(string line)
    {
        var hash = line.IndexOf('#');
        return hash < 0 ? line : line[..hash];
    }
}
