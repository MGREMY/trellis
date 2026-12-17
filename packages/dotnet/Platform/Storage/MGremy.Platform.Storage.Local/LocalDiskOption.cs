namespace MGremy.Platform.Storage.Local;

/// <summary>
///     The folder of a storage on the local disk.
/// </summary>
public sealed class LocalDiskOption
{
    /// <summary>Gets or sets the folder of the storage, created when missing. Each module gets a sub-folder.</summary>
    public string Path { get; set; } = "";
}
