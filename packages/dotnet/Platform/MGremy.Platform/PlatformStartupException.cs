namespace MGremy.Platform;

/// <summary>
///     The application cannot start: its modules, its configuration or its database are not in the expected state.
/// </summary>
public sealed class PlatformStartupException : Exception
{
    /// <summary>Gets every problem found, one sentence each.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Creates the exception.</summary>
    /// <param name="problems">Every problem found, one sentence each.</param>
    public PlatformStartupException(IReadOnlyList<string> problems)
      : base($"The application cannot start:{string.Concat(problems.Select(x => $"{Environment.NewLine}- {x}"))}")
    {
        Problems = problems;
    }

    /// <summary>Throws when there is at least one problem, with all of them.</summary>
    /// <param name="problems">Every problem found, one sentence each.</param>
    /// <exception cref="PlatformStartupException">At least one problem was found.</exception>
    public static void ThrowIfNotEmpty(IReadOnlyList<string> problems)
    {
        if (problems is not []) throw new PlatformStartupException(problems);
    }
}
