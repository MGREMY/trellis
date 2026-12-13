using MGremy.Platform.Storage.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Storage.S3.Extensions;

/// <summary>
///     Stores files in an S3 bucket.
/// </summary>
public static class Extensions
{
    extension(IStorageBuilder storage)
    {
        /// <summary>
        ///     Stores the files of the storage being defined in an S3 bucket, with a key prefix per module
        ///     (<c>{module}/{file}</c>). Works with AWS and with any S3-compatible service, such as MinIO or SeaweedFS.
        /// </summary>
        /// <param name="configure">Gives the bucket and how to reach it.</param>
        /// <returns>The storage builder.</returns>
        /// <example>
        ///     <code>
        /// services.AddStorage(s => s.UseS3(o =>
        /// {
        ///     o.Bucket = "files";
        ///     o.ServiceUrl = "http://localhost:8333";
        ///     o.AccessKey = "...";
        ///     o.SecretKey = "...";
        /// }));
        ///     </code>
        /// </example>
        public IStorageBuilder UseS3(Action<S3Option> configure)
        {
            var name = storage.Name;

            storage.Services.AddOptions<S3Option>(name)
                .Configure(configure)
                .Validate(o => !string.IsNullOrWhiteSpace(o.Bucket), $"S3Option.Bucket of the storage '{name}' must be set.")
                .Validate(
                    o => o.ServiceUrl is not null || !string.IsNullOrWhiteSpace(o.Region),
                    $"S3Option.Region of the storage '{name}' must be set for AWS, or S3Option.ServiceUrl for another service.")
                .Validate(
                    o => o.ServiceUrl is null || Uri.TryCreate(o.ServiceUrl, UriKind.Absolute, out _),
                    $"S3Option.ServiceUrl of the storage '{name}' must be an address, such as http://localhost:8333.")
                .Validate(
                    o => (o.AccessKey is null) == (o.SecretKey is null),
                    $"S3Option.AccessKey and S3Option.SecretKey of the storage '{name}' must be given together.")
                .ValidateOnStart();

            storage.Services.AddKeyedSingleton<IFileStorageEngine>(
                name,
                (sp, key) => new S3Engine(sp.GetRequiredService<IOptionsMonitor<S3Option>>().Get((string)key!)));

            return storage;
        }
    }
}
