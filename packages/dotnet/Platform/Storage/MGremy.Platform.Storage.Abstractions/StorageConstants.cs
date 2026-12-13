namespace MGremy.Platform.Storage.Abstractions;

/// <summary>
///     The names shared by the hosts, the modules and the engines of the file storage.
/// </summary>
public static class StorageConstants
{
    /// <summary>
    ///     The name of the default storage: the one <c>UseLocalDisk</c> or <c>UseS3</c> define when called on
    ///     <c>AddStorage</c> itself, and the one a module uses when it gives no name.
    /// </summary>
    public const string DefaultName = "default";
}
