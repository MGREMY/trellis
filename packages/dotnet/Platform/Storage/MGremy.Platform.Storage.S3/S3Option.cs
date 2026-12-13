namespace MGremy.Platform.Storage.S3;

/// <summary>
///     The bucket of a storage and how to reach it.
/// </summary>
public sealed class S3Option
{
    /// <summary>Gets or sets the bucket of the storage. It must exist: the storage does not create it.</summary>
    public string Bucket { get; set; } = "";

    /// <summary>
    ///     Gets or sets the address of an S3-compatible service, such as <c>http://localhost:8333</c> for SeaweedFS or
    ///     MinIO. <c>null</c> for AWS, which is then reached through <see cref="Region" />.
    /// </summary>
    public string? ServiceUrl { get; set; }

    /// <summary>Gets or sets the region, such as <c>eu-west-3</c>. Required for AWS, optional for another service.</summary>
    public string? Region { get; set; }

    /// <summary>
    ///     Gets or sets the access key. With <see cref="SecretKey" />, or both <c>null</c> to use the credentials of the
    ///     environment (variables, profile, role).
    /// </summary>
    public string? AccessKey { get; set; }

    /// <summary>Gets or sets the secret key, given with <see cref="AccessKey" />.</summary>
    public string? SecretKey { get; set; }
}
