# Storage

> **Read this when** you store or read files from a module, define a storage in a host, or change a
> storage engine.

The host defines named storages, each with its own engine: a default one, and others such as
`documents` in another bucket. A module declares the storages it uses; its files are kept apart from
the ones of every other module, in its own folder or key prefix ([domains](domains.md)).

| Package                                | Content                                                                                                                   |
| -------------------------------------- | ------------------------------------------------------------------------------------------------------------------------- |
| `MGremy.Platform.Storage.Abstractions` | `IFileStorageService`, `IFileStorageFactory`, `module.AddStorage(name)`, `services.AddStorage(...)`, `IFileStorageEngine` |
| `MGremy.Platform.Storage.Local`        | `UseLocalDisk(...)`: a folder of the disk, one sub-folder per module                                                      |
| `MGremy.Platform.Storage.S3`           | `UseS3(...)`: an S3 bucket (AWS, MinIO, SeaweedFS), one key prefix per module                                             |

## Host

```csharp
builder.Services.AddStorage(s => s
    .UseLocalDisk(o => o.Path = "/data/files")
    .Add("documents", d => d.UseS3(o =>
    {
        o.Bucket = "documents";
        o.ServiceUrl = "http://localhost:8333";   // null for AWS, with Region
        o.AccessKey = accessKey;                   // both null: the credentials of the environment
        o.SecretKey = secretKey;
    })));
```

- An engine called on `AddStorage` itself defines the storage `default`
  (`StorageConstants.DefaultName`); `Add(name, ...)` defines another one.
- `AddStorage` throws when called twice, when it defines no storage, when a storage is defined twice
  or has no engine.
- The options are validated at start, per storage: the path, the bucket, the region or the address,
  the access key and the secret key together.
- The local disk folder must be shared by every instance, or the application must run once.

## Module

```csharp
blogs.AddStorage().AddStorage("documents");
```

| The module injects (keyed by its id) | Gives                                              |
| ------------------------------------ | -------------------------------------------------- |
| `IFileStorageService`                | the default storage, when the module uses it       |
| `IFileStorageFactory`                | any storage the module uses: `Create("documents")` |

| Method        | Does                                                                                                                                                     |
| ------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `SaveAsync`   | writes a stream (read as it goes, never held whole) or bytes, replacing the file; the stream is left open; a `null` name generates one; returns the name |
| `GetAsync`    | opens a file; `FileNotFoundException` when it does not exist                                                                                             |
| `ExistsAsync` | tells whether a file exists                                                                                                                              |
| `DeleteAsync` | deletes a file, nothing when it does not exist                                                                                                           |

## File names

A file name is relative, with `/` between folders: `exports/2026/blogs.csv`. It must not be empty,
start with `/`, contain `\`, or have a `.` or `..` segment: such a name throws an
`ArgumentException` (`FileNames.ThrowIfInvalid`). This is what keeps a module inside its folder or
prefix. On the disk a file lives in `{Path}/{module}/{name}`, in S3 at the key `{module}/{name}`.

## Pitfalls

- A module using a storage the host does not define stops the start, naming the modules and the
  storage.
- `IFileStorageService` is registered for the default storage only: a module using `documents` alone
  injects `IFileStorageFactory`.
- The engines do not create the S3 bucket: it must exist.
