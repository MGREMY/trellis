---
name: Storage
order: 5
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/dotnet/Platform/Storage'
---

# Storage

The host defines named storages, on the local disk or in S3. Each module has its own files in them,
apart from the ones of the other modules.

## In a module

The module references **MGremy.Platform.Storage.Abstractions** and declares the storages it uses,
the default one and others by name:

```csharp
blogs.AddStorage().AddStorage("documents");
```

It injects, with its id as key:

| Service               | Gives                                                  |
| --------------------- | ------------------------------------------------------ |
| `IFileStorageService` | The default storage, when the module declared it       |
| `IFileStorageFactory` | Any storage the module declared: `Create("documents")` |

```csharp
using MGremy.Platform.Storage.Abstractions;
using Microsoft.Extensions.DependencyInjection;

public sealed class BlogExport
{
    private readonly IFileStorageService _files;
    private readonly IFileStorageService _documents;

    public BlogExport(
        [FromKeyedServices(BlogsModule.Id)] IFileStorageService files,
        [FromKeyedServices(BlogsModule.Id)] IFileStorageFactory storages)
    {
        _files = files;
        _documents = storages.Create("documents");
    }

    public async Task<string> SaveAsync(Stream csv, CancellationToken ct)
    {
        return await _files.SaveAsync(csv, "exports/2026/blogs.csv", ct);
    }

    public async Task<Stream?> OpenDocumentAsync(string name, CancellationToken ct)
    {
        return await _documents.ExistsAsync(name, ct) ? await _documents.GetAsync(name, ct) : null;
    }
}
```

| Method        | Does                                                                                                 |
| ------------- | ---------------------------------------------------------------------------------------------------- |
| `SaveAsync`   | Writes a stream or bytes, replacing the file, and returns its name. Without a name, it generates one |
| `GetAsync`    | Opens the file, for the caller to dispose; `FileNotFoundException` when it does not exist            |
| `ExistsAsync` | Tells whether the file exists                                                                        |
| `DeleteAsync` | Deletes the file, nothing when it does not exist                                                     |

## In a host

```csharp
using MGremy.Platform.Storage.Abstractions.Extensions;
using MGremy.Platform.Storage.Local.Extensions;
using MGremy.Platform.Storage.S3.Extensions;

builder.Services.AddStorage(s => s
    .UseLocalDisk(o => o.Path = "/data/files")
    .Add("documents", d => d.UseS3(o =>
    {
        o.Bucket = "documents";
        o.ServiceUrl = "http://localhost:8333";
        o.AccessKey = builder.Configuration["S3:AccessKey"];
        o.SecretKey = builder.Configuration["S3:SecretKey"];
    })));
```

An engine chosen on `AddStorage` itself defines the default storage, named `default`. `Add` defines
another one.

The host does not start when a module uses a storage it does not define. `AddStorage` is called
once; it refuses a storage defined twice or without engine.

### Local disk

`UseLocalDisk`, from **MGremy.Platform.Storage.Local**:

| Option | Default  | Role                                        |
| ------ | -------- | ------------------------------------------- |
| `Path` | Required | Folder of the storage, created when missing |

A file is in `{Path}/{module}/{name}`. Several instances must share the folder.

### S3

`UseS3`, from **MGremy.Platform.Storage.S3**, for AWS or a compatible service such as MinIO or
SeaweedFS:

| Option       | Default  | Role                                            |
| ------------ | -------- | ----------------------------------------------- |
| `Bucket`     | Required | The bucket. It must exist: it is not created    |
| `ServiceUrl` | `null`   | Address of a compatible service, `null` for AWS |
| `Region`     | `null`   | Region, required for AWS                        |
| `AccessKey`  | `null`   | Access key, given with `SecretKey`              |
| `SecretKey`  | `null`   | Secret key, given with `AccessKey`              |

A file is at the key `{module}/{name}`. Without keys, the credentials come from the environment
(variables, profile, role):

```csharp
builder.Services.AddStorage(s => s.UseS3(o =>
{
    o.Bucket = "my-app-files";
    o.Region = "eu-west-3";
}));
```

The options are checked when the host starts, but the bucket is not reached.

## File names

A name is relative, with `/` between folders: `exports/2026/blogs.csv`. An `ArgumentException`
refuses a name that:

- is empty,
- starts with `/`,
- contains `\`,
- has a `.` or `..` segment.

`FileNames.ThrowIfInvalid(name)` applies the same rule, to check a name earlier. Do not end a name
with `/`: the rule accepts it, the local disk cannot write it.

## Limits

- A stream is read as it goes, never held whole in memory. It is saved from its start when it can
  seek.
- `SaveAsync` leaves the stream open: the code that opened it disposes it.
- There is no listing of the files, and no public address for a file.
- The local disk writes in place: a write that fails leaves an incomplete file.
