using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using MGremy.Platform.Storage.Abstractions;

namespace MGremy.Platform.Storage.S3;

/// <summary>
///     One storage in an S3 bucket: the files of a module are under its own key prefix. One client for the storage,
///     shared by every module.
/// </summary>
internal sealed class S3Engine : IFileStorageEngine, IDisposable
{
    private readonly AmazonS3Client _client;
    private readonly string _bucket;

    public S3Engine(S3Option option)
    {
        var config = option.ServiceUrl is null
            ? new AmazonS3Config { RegionEndpoint = RegionEndpoint.GetBySystemName(option.Region) }
            // A service other than AWS: its address, and the bucket in the path rather than in the host name
            : new AmazonS3Config { ServiceURL = option.ServiceUrl, ForcePathStyle = true, AuthenticationRegion = option.Region };

        _client = option.AccessKey is null
            ? new AmazonS3Client(config)
            : new AmazonS3Client(new BasicAWSCredentials(option.AccessKey, option.SecretKey), config);
        _bucket = option.Bucket;
    }

    public IFileStorageService Open(string moduleId)
    {
        return new S3FileStorageService(_client, _bucket, $"{moduleId}/");
    }

    public void Dispose()
    {
        _client.Dispose();
    }
}
