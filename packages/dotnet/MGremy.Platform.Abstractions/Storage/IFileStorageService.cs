namespace MGremy.Platform.Abstractions.Storage;

/// <summary>
///     Stores files and reads them back by name.
/// </summary>
public interface IFileStorageService
{
    /// <summary>Opens a stored file for reading.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The stream of the file, which the caller disposes.</returns>
    Task<Stream> GetAsync(string fileName, CancellationToken ct = default);

    /// <summary>Creates an empty file with a generated name.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The name of the new file.</returns>
    Task<string> CreateAsync(CancellationToken ct = default);

    /// <summary>Writes a stream to a file.</summary>
    /// <param name="stream">The content to write.</param>
    /// <param name="fileName">The name of the file, or <c>null</c> to generate one.</param>
    /// <param name="append">Whether to add to the end of an existing file instead of replacing it.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The name of the file.</returns>
    Task<string> SaveAsync(Stream stream, string? fileName = null, bool append = false, CancellationToken ct = default);

    /// <summary>Writes bytes to a file.</summary>
    /// <param name="bytes">The content to write.</param>
    /// <param name="fileName">The name of the file, or <c>null</c> to generate one.</param>
    /// <param name="append">Whether to add to the end of an existing file instead of replacing it.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The name of the file.</returns>
    Task<string> SaveAsync(byte[] bytes, string? fileName = null, bool append = false, CancellationToken ct = default);

    /// <summary>Tells whether a file exists.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><c>true</c> when the file exists.</returns>
    Task<bool> ExistsAsync(string fileName, CancellationToken ct = default);

    /// <summary>Deletes a file; does nothing when it does not exist.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="ct">The cancellation token.</param>
    Task DeleteAsync(string fileName, CancellationToken ct = default);
}
