namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     The rule every engine applies to the file names, so that a name valid on one storage is valid on every other.
/// </summary>
public static class FileNames
{
    /// <summary>Throws when <paramref name="fileName" /> is not a valid file name.</summary>
    /// <param name="fileName">The name, relative, with <c>/</c> between folders.</param>
    /// <exception cref="ArgumentException">
    ///     The name is empty, starts with <c>/</c>, contains <c>\</c> or a <c>..</c> segment.
    /// </exception>
    public static void ThrowIfInvalid(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        // A rooted name or a ".." segment would reach the files of another module; "\" is a separator on Windows only
        if (fileName.StartsWith('/') || fileName.Contains('\\') || fileName.Split('/').Contains(".."))
            throw new ArgumentException(
                $"The file name '{fileName}' is not valid: it must be relative, with '/' between folders and no '..'.",
                nameof(fileName));
    }
}
