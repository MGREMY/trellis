using MGremy.Platform.Abstractions.Storage;

namespace MGremy.Platform.Storage;

/// <summary>
///     Stores files in one folder of the local disk. Every method takes and returns file names relative to that folder.
/// </summary>
internal sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    public LocalFileStorageService(string dataPath)
    {
        _rootPath = Path.GetFullPath(dataPath);

        Directory.CreateDirectory(_rootPath);
    }

    public Task<Stream> GetAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult<Stream>(File.OpenRead(GetSafePath(fileName)));
    }

    public Task<string> CreateAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var fileName = Guid.NewGuid().ToString();

        using var _ = File.Create(GetSafePath(fileName));

        return Task.FromResult(fileName);
    }

    public async Task<string> SaveAsync(
        Stream stream,
        string? fileName = null,
        bool append = false,
        CancellationToken ct = default)
    {
        fileName ??= Guid.NewGuid().ToString();
        var filePath = GetSafePath(fileName);

        // The name is checked first: a rejected name must not move the stream of the caller
        if (stream.CanSeek)
            stream.Seek(0, SeekOrigin.Begin);

        await using var fileStream = new FileStream(filePath, append ? FileMode.Append : FileMode.Create, FileAccess.Write);

        await stream.CopyToAsync(fileStream, ct);

        return Path.GetRelativePath(_rootPath, filePath);
    }

    public async Task<string> SaveAsync(
        byte[] bytes,
        string? fileName = null,
        bool append = false,
        CancellationToken ct = default)
    {
        await using var memoryStream = new MemoryStream(bytes);

        return await SaveAsync(memoryStream, fileName, append, ct);
    }

    public Task<bool> ExistsAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult(File.Exists(GetSafePath(fileName)));
    }

    public Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        File.Delete(GetSafePath(fileName));

        return Task.CompletedTask;
    }

    /// <summary>Resolves <paramref name="fileName" /> inside the storage folder.</summary>
    /// <exception cref="ArgumentException">
    ///     The resolved path is outside the storage folder (absolute path, <c>..</c> segments...).
    /// </exception>
    private string GetSafePath(string fileName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, fileName));
        var relativePath = Path.GetRelativePath(_rootPath, fullPath);

        var isOutside = relativePath is "." or ".."
                        || relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        || Path.IsPathRooted(relativePath);

        if (isOutside)
            throw new ArgumentException($"File name '{fileName}' resolves outside of the storage folder.", nameof(fileName));

        return fullPath;
    }
}
