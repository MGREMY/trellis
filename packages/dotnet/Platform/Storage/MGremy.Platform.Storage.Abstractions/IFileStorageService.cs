namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     Stores the files of a module and reads them back by name. Every storage behaves the same, whether on the local
///     disk or in an S3 bucket.
/// </summary>
/// <remarks>
///     A file name is relative, with <c>/</c> between folders, such as <c>exports/2026/blogs.csv</c>. It must not be
///     empty, start with <c>/</c>, contain <c>\</c> or a <c>.</c> or <c>..</c> segment: such a name throws an
///     <see cref="ArgumentException" /> (see <see cref="FileNames.ThrowIfInvalid" />). The files of a module cannot be
///     reached from another module.
/// </remarks>
public interface IFileStorageService
{
    /// <summary>Opens a stored file for reading.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The stream of the file, which the caller disposes.</returns>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    Task<Stream> GetAsync(string fileName, CancellationToken ct = default);

    /// <summary>
    ///     Writes a stream to a file, replacing it when it exists. The stream is read as it goes: a large file is never
    ///     held in memory whole. It is left open: the caller disposes it.
    /// </summary>
    /// <param name="stream">The content to write, from its start when it can seek.</param>
    /// <param name="fileName">The name of the file, or <c>null</c> to generate one.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The name of the file.</returns>
    Task<string> SaveAsync(Stream stream, string? fileName = null, CancellationToken ct = default);

    /// <summary>Writes bytes to a file, replacing it when it exists.</summary>
    /// <param name="bytes">The content to write.</param>
    /// <param name="fileName">The name of the file, or <c>null</c> to generate one.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The name of the file.</returns>
    Task<string> SaveAsync(byte[] bytes, string? fileName = null, CancellationToken ct = default);

    /// <summary>Tells whether a file exists.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><c>true</c> when the file exists.</returns>
    Task<bool> ExistsAsync(string fileName, CancellationToken ct = default);

    /// <summary>Deletes a file; does nothing when it does not exist.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task completed once the file is deleted.</returns>
    Task DeleteAsync(string fileName, CancellationToken ct = default);
}
