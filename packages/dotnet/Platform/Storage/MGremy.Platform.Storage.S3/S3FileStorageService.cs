using System.IO.Pipelines;
using System.Net;
using Amazon.S3;
using Amazon.S3.Transfer;
using MGremy.Platform.Storage.Abstractions;

namespace MGremy.Platform.Storage.S3;

/// <summary>
///     Stores the files of one module under its key prefix in a bucket. The client belongs to the engine.
/// </summary>
internal sealed class S3FileStorageService : IFileStorageService
{
    private readonly IAmazonS3 _client;
    private readonly string _bucket;
    private readonly string _prefix;

    public S3FileStorageService(IAmazonS3 client, string bucket, string prefix)
    {
        _client = client;
        _bucket = bucket;
        _prefix = prefix;
    }

    public async Task<Stream> GetAsync(string fileName, CancellationToken ct = default)
    {
        try
        {
            var response = await _client.GetObjectAsync(_bucket, GetKey(fileName), ct);

            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode is HttpStatusCode.NotFound)
        {
            throw new FileNotFoundException($"The file '{fileName}' does not exist.", fileName, exception);
        }
    }

    public async Task<string> SaveAsync(Stream stream, string? fileName = null, CancellationToken ct = default)
    {
        fileName ??= Guid.NewGuid().ToString();
        var key = GetKey(fileName);

        // The name is checked first: a rejected name must not move the stream of the caller
        if (stream.CanSeek)
            stream.Seek(0, SeekOrigin.Begin);

        // The stream belongs to the caller, so it is left open. The client ignores AutoCloseStream when the stream cannot
        // seek: it then closes the one of the pipe
        var content = stream.CanSeek
            ? stream
            : PipeReader.Create(stream, new StreamPipeReaderOptions(leaveOpen: true)).AsStream();

        // Sends a large or unknown-length stream in parts, so that it is never held in memory whole
        using var transfer = new TransferUtility(_client);
        await transfer.UploadAsync(
            new TransferUtilityUploadRequest
            {
                BucketName = _bucket,
                Key = key,
                InputStream = content,
                AutoCloseStream = false,
            },
            ct);

        return fileName;
    }

    public async Task<string> SaveAsync(byte[] bytes, string? fileName = null, CancellationToken ct = default)
    {
        await using var memoryStream = new MemoryStream(bytes);

        return await SaveAsync(memoryStream, fileName, ct);
    }

    public async Task<bool> ExistsAsync(string fileName, CancellationToken ct = default)
    {
        try
        {
            await _client.GetObjectMetadataAsync(_bucket, GetKey(fileName), ct);

            return true;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode is HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task DeleteAsync(string fileName, CancellationToken ct = default)
    {
        // S3 answers the same whether the object existed or not
        await _client.DeleteObjectAsync(_bucket, GetKey(fileName), ct);
    }

    private string GetKey(string fileName)
    {
        FileNames.ThrowIfInvalid(fileName);

        return _prefix + fileName;
    }
}
