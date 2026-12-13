# Back tests

> **Read this when** you write a .NET test, add a test project or a container fixture, or touch the
> test infrastructure or the coverage.

The .NET tests use xUnit v3 on Microsoft.Testing.Platform, Shouldly, NSubstitute and Testcontainers.
`packages/dotnet/tests/Directory.Build.props` gives every `*.Tests` project these packages, the
reference to `MGremy.Tests.Shared` and the global usings (`Xunit`, `Shouldly`,
`MGremy.Tests.Shared.Categories`): a test project only references what it tests.

## Layout

`packages/dotnet/tests` mirrors the sources, folders included: one `<Package>.Tests` per package.

```
tests/
├── MGremy.Tests.Shared/                 Library, not a test project
│   ├── Categories/TestCategory.cs       The Category trait: Unit, Integration, Functional
│   ├── Conventions/TestConvention.cs    ShouldFollowTestConventions()
│   ├── Containers/                      ContainersFixture (PostgreSQL), RedisFixture, RabbitMqFixture, SeaweedFsFixture
│   └── Database/                        TestDatabase, DatabaseReset (Respawn), DatabaseSchema
├── MGremy.Specifications.Tests/
└── Platform/
    ├── MGremy.Platform.Tests/ ...       One per package of Platform/
    ├── Caching/ Storage/ Realtime/ Scheduling/ Messaging/
    └── TestModules/                     The "samples" module: Contracts, Abstractions, Services, Host
```

## Writing a test

All the tests of a class stay together: one `public sealed partial class <Class>Tests`, one file per
kind, each holding a nested class with its category.

```csharp
// FileNames.Unit.cs
public sealed partial class FileNamesTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        [Theory]
        [InlineData("../x"), InlineData("a/./b"), InlineData("/x")]
        public void ThrowIfInvalid_NameLeavingTheModule_Throws(string name)
        {
            Should.Throw<ArgumentException>(() => FileNames.ThrowIfInvalid(name));
        }
    }
}
```

- Names: `Method_Context_ExpectedResult`. Pass `TestContext.Current.CancellationToken` to async
  calls.
- Each test project has `Conventions/TestConvention.Unit.cs`, which calls
  `typeof(Unit).Assembly.ShouldFollowTestConventions()`: every test is in a nested `Unit`,
  `Integration` or `Functional` class of a `<Class>Tests`, carrying its trait once, and nowhere
  else.
- A test asserts the expected behaviour, never the current one, and is never skipped.

| Kind          | Runs                                                                           | Docker |
| ------------- | ------------------------------------------------------------------------------ | ------ |
| `Unit`        | in memory: the logic, the registrations, the startup checks                    | no     |
| `Integration` | against the real engine in a container: PostgreSQL, Redis, RabbitMQ, SeaweedFS | yes    |
| `Functional`  | over HTTP on a `TestServer` (`MGremy.Platform.AspNetCore*.Tests`)              | no     |

The engines of one domain are tested against the same behaviours: what `IFileStorageService`
promises holds on the local disk and on S3.

## Containers

Each container fixture of `MGremy.Tests.Shared` is an assembly fixture, declared by the projects
needing it in their `AssemblyInfo.cs`:

```csharp
[assembly: AssemblyFixture(typeof(MGremy.Tests.Shared.Containers.RedisFixture))]
```

| Fixture             | Image                          | Used by                                                                                                     | Isolation of a test                                                         |
| ------------------- | ------------------------------ | ----------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------- |
| `ContainersFixture` | `postgres:18.3`                | EntityFrameworkCore, Messaging.Storage.EntityFrameworkCore, Messaging.Transport.RabbitMq, Scheduling.Quartz | its own database (`TestDatabase`)                                           |
| `RedisFixture`      | `redis:8.6`                    | Caching.FusionCache.Redis, Realtime.Redis                                                                   | `FlushAsync` (`FLUSHALL`)                                                   |
| `RabbitMqFixture`   | `rabbitmq:4-management-alpine` | Messaging.Transport.RabbitMq                                                                                | its own virtual host (`CreateVirtualHostAsync`), through the management API |
| `SeaweedFsFixture`  | SeaweedFS (S3 API)             | Storage.S3                                                                                                  | its own bucket                                                              |

- A container starts lazily, on the first `EnsureStartedAsync`, never when xUnit creates the
  fixture: a `Category=Unit` run needs no Docker. A test needing it calls `EnsureStartedAsync`
  first, usually in its `InitializeAsync`.
- A container starts once per test assembly and is shared by its tests. The integration classes of a
  project join one collection (`TestInfrastructure/*Collection.cs`), so they run one after the
  other.
- `TestDatabase` gives a test a database of its own on the PostgreSQL container, dropped after it:
  the tests of the platform create different schemas. `ContainersFixture.ResetAsync` (Respawn)
  empties the default database instead, for a project whose tests share one schema.
  `DatabaseSchema.CreateAsync` applies the migrations of a context, or creates its schema from the
  model when it has none.

## Testing over HTTP

The tests of `MGremy.Platform.AspNetCore` build a real `WebApplication` on a `TestServer`
(`TestInfrastructure/TestApi.cs`), with test modules (`AlphaEndpoints`), an authentication driven by
a header (`TestAuthentication`) and a fake `ICurrentUser`. Every host of these tests registers an
`ICurrentUser`, as an application must ([aspnetcore](aspnetcore.md#pitfalls)).

What a host loads cannot be observed from the test process, where an earlier test may already have
loaded it: `MGremy.Platform.Tests` runs the host of the samples module in a fresh process
(`SamplesHostProcess`) and reads the assemblies it printed.

## Commands

```bash
pnpm exec nx run-many -t test -p 'MGremy.*'
pnpm exec nx test MGremy.Platform.Storage.S3.Tests
dotnet test --solution MGremy.slnx --filter-trait "Category=Unit"
```

The Nx targets run without restore: run `dotnet restore MGremy.slnx` first
([overview](overview.md#commands)).

## Coverage

The .NET tests always collect their coverage with coverlet.MTP:

- The `test` target options of the `@nx/dotnet` entry of `nx.json` add `--coverlet` and
  `--results-directory coverage/packages/dotnet/<test project>` to `dotnet test`.
- `tests/testconfig.json`, linked into every test project, counts the `MGremy.*` assemblies only
  (not the tests nor `MGremy.Tests.Shared`) and writes Cobertura.
- The report is `coverage/packages/dotnet/<test project>/coverage.cobertura.<timestamp>.xml`,
  uploaded to Codecov with the `dotnet` flag ([ci](../common/ci-and-release.md)). The timestamp is
  coverlet's: delete the folder to drop the old reports.

Never pass `--coverage` to a .NET test target: it is forwarded to `dotnet test`, which rejects the
unknown option.

## Pitfalls

- Integration tests fail when Docker is not running.
- A test using a container without `EnsureStartedAsync` throws: the connection string is not
  available before the start.
- A test reusing the database, the virtual host or the bucket of another test depends on the order
  of the tests: give it its own, or reset it.
- A `dotnet test` filter selecting no test in a project exits with code `8`.
