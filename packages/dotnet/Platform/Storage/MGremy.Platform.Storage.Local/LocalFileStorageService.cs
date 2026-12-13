using MGremy.Platform.Storage.Abstractions;

namespace MGremy.Platform.Storage.Local;

/// <summary>
///     Stores the files of one module in its folder of the local disk. Every method takes and returns file names relative
///     to that folder, with <c>/</c> between folders whatever the system.
/// </summary>
internal sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _rootPath;

    public LocalFileStorageService(string rootPath)
    {
        _rootPath = rootPath;

        Directory.CreateDirectory(_rootPath);
    }

    public Task<Stream> GetAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var filePath = GetPath(fileName);

        // A missing folder gives a DirectoryNotFoundException: every engine reports a missing file the same way
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"The file '{fileName}' does not exist.", fileName);

        return Task.FromResult<Stream>(File.OpenRead(filePath));
    }

    public async Task<string> SaveAsync(Stream stream, string? fileName = null, CancellationToken ct = default)
    {
        fileName ??= Guid.NewGuid().ToString();
        var filePath = GetPath(fileName);

        // The name is checked first: a rejected name must not move the stream of the caller
        if (stream.CanSeek)
            stream.Seek(0, SeekOrigin.Begin);

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        await using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        await stream.CopyToAsync(fileStream, ct);

        return fileName;
    }

    public async Task<string> SaveAsync(byte[] bytes, string? fileName = null, CancellationToken ct = default)
    {
        await using var memoryStream = new MemoryStream(bytes);

        return await SaveAsync(memoryStream, fileName, ct);
    }

    public Task<bool> ExistsAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult(File.Exists(GetPath(fileName)));
    }

    public Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var filePath = GetPath(fileName);

        // File.Delete throws when the folder of the file is missing
        if (File.Exists(filePath))
            File.Delete(filePath);

        return Task.CompletedTask;
    }

    private string GetPath(string fileName)
    {
        FileNames.ThrowIfInvalid(fileName);

        return Path.Combine(_rootPath, fileName.Replace('/', Path.DirectorySeparatorChar));
    }
}
