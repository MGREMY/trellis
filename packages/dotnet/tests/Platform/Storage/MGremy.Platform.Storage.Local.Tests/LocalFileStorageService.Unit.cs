using System.Text;
using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.Storage.Abstractions;
using MGremy.Platform.Storage.Abstractions.Extensions;
using MGremy.Platform.Storage.Local.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Storage.Local.Tests;

public sealed partial class LocalFileStorageServiceTests
{
    /// <summary>Works in a temporary folder, through the storage of two modules: the service is internal.</summary>
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit : IDisposable
    {
        public static TheoryData<string> OutsideNames => new(
            "../outside.txt",
            "sub/../../outside.txt",
            "../data-sibling/file.txt",
            "sub/../inside.txt",
            "sub\\file.txt",
            "",
            ".",
            "..");

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly string _root = Path.Combine(Path.GetTempPath(), $"mgremy-storage-tests-{Guid.NewGuid():N}");
        private readonly string _dataPath;
        private readonly IHost _host;
        private readonly IFileStorageService _storage;

        public Unit()
        {
            _dataPath = Path.Combine(_root, "data");
            _host = Build(_dataPath);
            // The folder of alpha: every file of these tests is under it
            _dataPath = Path.Combine(_dataPath, AlphaDefinition.ModuleId);
            _storage = _host.Services.GetRequiredKeyedService<IFileStorageService>(AlphaDefinition.ModuleId);
        }

        public void Dispose()
        {
            _host.Dispose();
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        [Fact]
        public void Open_MissingFolder_CreatesTheFolderOfTheModule()
        {
            Directory.Exists(_dataPath).ShouldBeTrue();
        }

        [Fact]
        public async Task SaveAsync_SameNameInTwoModules_KeepsTwoFiles()
        {
            var beta = _host.Services.GetRequiredKeyedService<IFileStorageService>(BetaDefinition.ModuleId);

            await _storage.SaveAsync("alpha"u8.ToArray(), "file.txt", Ct);
            await beta.SaveAsync("beta"u8.ToArray(), "file.txt", Ct);

            (await File.ReadAllTextAsync(Path.Combine(_root, "data", "alpha", "file.txt"), Ct)).ShouldBe("alpha");
            (await File.ReadAllTextAsync(Path.Combine(_root, "data", "beta", "file.txt"), Ct)).ShouldBe("beta");
        }

        [Fact]
        public async Task SaveAsync_NameWithFolders_CreatesThem()
        {
            await _storage.SaveAsync("x"u8.ToArray(), "work/2026/a.txt", Ct);

            File.Exists(Path.Combine(_dataPath, "work", "2026", "a.txt")).ShouldBeTrue();
        }

        [Fact]
        public async Task StartAsync_EmptyPath_Refuses()
        {
            using var host = Build(" ");

            await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync(Ct));
        }

        [Fact]
        public async Task SaveAsync_BytesWithoutName_WritesContentUnderGeneratedName()
        {
            var name = await _storage.SaveAsync("hello"u8.ToArray(), ct: Ct);

            Guid.TryParse(name, out _).ShouldBeTrue();
            (await File.ReadAllTextAsync(Path.Combine(_dataPath, name), Ct)).ShouldBe("hello");
        }

        [Fact]
        public async Task SaveAsync_ExistingName_OverwritesContent()
        {
            await _storage.SaveAsync("long content"u8.ToArray(), "file.txt", Ct);

            var name = await _storage.SaveAsync("new"u8.ToArray(), "file.txt", Ct);

            name.ShouldBe("file.txt");
            (await File.ReadAllTextAsync(Path.Combine(_dataPath, name), Ct)).ShouldBe("new");
        }

        [Fact]
        public async Task SaveAsync_StreamNotAtStart_SavesWholeStream()
        {
            using var stream = new MemoryStream("whole"u8.ToArray());
            stream.Seek(0, SeekOrigin.End);

            var name = await _storage.SaveAsync(stream, ct: Ct);

            (await File.ReadAllTextAsync(Path.Combine(_dataPath, name), Ct)).ShouldBe("whole");
        }

        [Fact]
        public async Task SaveAsync_Stream_LeavesItOpen()
        {
            using var stream = new MemoryStream("open"u8.ToArray());

            await _storage.SaveAsync(stream, ct: Ct);

            stream.CanRead.ShouldBeTrue();
        }

        [Fact]
        public async Task SaveAsync_StreamThatCannotSeek_SavesIt()
        {
            await using var stream = new ForwardOnlyStream("forward"u8.ToArray());

            var name = await _storage.SaveAsync(stream, ct: Ct);

            (await File.ReadAllTextAsync(Path.Combine(_dataPath, name), Ct)).ShouldBe("forward");
        }

        [Fact]
        public async Task GetAsync_SavedFile_ReturnsReadableStream()
        {
            var name = await _storage.SaveAsync("content"u8.ToArray(), ct: Ct);

            await using var stream = await _storage.GetAsync(name, Ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            (await reader.ReadToEndAsync(Ct)).ShouldBe("content");
        }

        [Fact]
        public async Task GetAsync_MissingFile_ThrowsFileNotFoundException()
        {
            await Should.ThrowAsync<FileNotFoundException>(() => _storage.GetAsync("missing.txt", Ct));
        }

        [Fact]
        public async Task ExistsAsync_SavedAndMissingFiles_ReturnsWhetherFileExists()
        {
            var name = await _storage.SaveAsync("x"u8.ToArray(), ct: Ct);

            (await _storage.ExistsAsync(name, Ct)).ShouldBeTrue();
            (await _storage.ExistsAsync("missing.txt", Ct)).ShouldBeFalse();
        }

        [Fact]
        public async Task DeleteAsync_SavedFile_RemovesIt()
        {
            var name = await _storage.SaveAsync("x"u8.ToArray(), ct: Ct);

            await _storage.DeleteAsync(name, Ct);

            File.Exists(Path.Combine(_dataPath, name)).ShouldBeFalse();
        }

        [Fact]
        public async Task DeleteAsync_MissingFile_DoesNotThrow()
        {
            await Should.NotThrowAsync(() => _storage.DeleteAsync("missing.txt", Ct));
        }

        [Fact]
        public async Task AnyMethod_CancelledToken_ThrowsOperationCanceledException()
        {
            using var cancelled = new CancellationTokenSource();
            await cancelled.CancelAsync();

            await Should.ThrowAsync<OperationCanceledException>(() => _storage.ExistsAsync("file.txt", cancelled.Token));
        }

        [Theory]
        [MemberData(nameof(OutsideNames))]
        public async Task AnyMethod_NameOutsideFolder_ThrowsArgumentExceptionWithoutTouchingFiles(string name)
        {
            await ShouldRejectWithoutTouchingFilesAsync(name);
        }

        [Fact]
        public async Task AnyMethod_RootedNameOutsideFolder_ThrowsArgumentExceptionWithoutTouchingFiles()
        {
            // A rooted name owned by the test (never a system file): a regression of the guard can only touch _root.
            await ShouldRejectWithoutTouchingFilesAsync(Path.Combine(_root, "outside.txt"));
        }

        [Fact]
        public async Task ExistsAsync_NameOutsideFolder_ReportsFileNameParameter()
        {
            var exception = await Should.ThrowAsync<ArgumentException>(() => _storage.ExistsAsync("../outside.txt", Ct));

            exception.ParamName.ShouldBe("fileName");
        }

        [Fact]
        public async Task SaveAsync_NameOutsideFolder_LeavesTheStreamOfTheCallerAlone()
        {
            using var stream = new MemoryStream("abc"u8.ToArray());
            stream.Seek(2, SeekOrigin.Begin);

            await Should.ThrowAsync<ArgumentException>(() => _storage.SaveAsync(stream, "../outside.txt", Ct));

            stream.Position.ShouldBe(2);
        }

        private static IHost Build(string path)
        {
            var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Modules:Alpha:Enabled"] = "true",
                ["Modules:Beta:Enabled"] = "true"
            });
            builder.Services.AddStorage(s => s.UseLocalDisk(o => o.Path = path));
            builder.AddModules(m => m
                .Module<AlphaDefinition>(module => module.AddStorage())
                .Module<BetaDefinition>(module => module.AddStorage()));

            return builder.Build();
        }


        /// <summary>
        /// Every method rejects <paramref name="name"/> and nothing under <see cref="_root" /> (the parent of the data
        /// folder, where every outside name of these tests resolves) is created, rewritten or deleted.
        /// </summary>
        /// <param name="name">Name expected to be rejected (it resolves outside of the data folder).</param>
        private async Task ShouldRejectWithoutTouchingFilesAsync(string name)
        {
            await File.WriteAllTextAsync(Path.Combine(_root, "outside.txt"), "keep", Ct);
            var before = SnapshotRoot();

            await Should.ThrowAsync<ArgumentException>(() => _storage.GetAsync(name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _storage.ExistsAsync(name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _storage.SaveAsync("x"u8.ToArray(), name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _storage.DeleteAsync(name, Ct));

            SnapshotRoot().ShouldBe(before);
        }

        /// <summary>Every directory and file under <see cref="_root" />, with file sizes.</summary>
        private string[] SnapshotRoot()
        {
            return new DirectoryInfo(_root)
                .EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
                .Select(x => x is FileInfo file ? $"{file.FullName}:{file.Length}" : x.FullName)
                .Order(StringComparer.Ordinal)
                .ToArray();
        }

        private sealed class AlphaDefinition : IModuleDefinition
        {
            public const string ModuleId = "alpha";

            public string Id => ModuleId;
            public IReadOnlyList<string> Requires => [];
            public IReadOnlyList<string> Optional => [];
            public IReadOnlyList<string> Permissions => [];
        }

        private sealed class BetaDefinition : IModuleDefinition
        {
            public const string ModuleId = "beta";

            public string Id => ModuleId;
            public IReadOnlyList<string> Requires => [];
            public IReadOnlyList<string> Optional => [];
            public IReadOnlyList<string> Permissions => [];
        }

        /// <summary>A stream like a request body: readable once, from the start.</summary>
        private sealed class ForwardOnlyStream : MemoryStream
        {
            public ForwardOnlyStream(byte[] bytes) : base(bytes)
            {
            }

            public override bool CanSeek => false;

            public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
        }
    }
}
