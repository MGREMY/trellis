using System.Security.Cryptography;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using MGremy.Platform.Storage.Abstractions;
using MGremy.Platform.Storage.S3.Tests.TestInfrastructure;
using MGremy.Tests.Shared.Containers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace MGremy.Platform.Storage.S3.Tests;

public sealed partial class S3FileStorageServiceTests
{
    /// <summary>The storage of two modules in one bucket of SeaweedFS, a bucket of its own for each test.</summary>
    [Trait(TestCategory.Name, TestCategory.Integration)]
    public sealed class Integration(SeaweedFsFixture seaweedFs) : IAsyncLifetime
    {
        private const string AccessKey = "test";
        private const string SecretKey = "test";

        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        private readonly string _bucket = $"test-{Guid.NewGuid():N}";
        private AmazonS3Client _client = null!;
        private IHost _host = null!;
        private IFileStorageService _alpha = null!;
        private IFileStorageService _beta = null!;

        public async ValueTask InitializeAsync()
        {
            await seaweedFs.EnsureStartedAsync();

            // The package uses a bucket, it never creates one
            _client = new AmazonS3Client(
                new BasicAWSCredentials(AccessKey, SecretKey),
                new AmazonS3Config { ServiceURL = seaweedFs.ServiceUrl, ForcePathStyle = true });
            await _client.PutBucketAsync(_bucket, Ct);

            _host = S3Host.Build(o =>
            {
                o.Bucket = _bucket;
                o.ServiceUrl = seaweedFs.ServiceUrl;
                o.AccessKey = AccessKey;
                o.SecretKey = SecretKey;
            });
            _alpha = _host.Services.GetRequiredKeyedService<IFileStorageService>(AlphaDefinition.ModuleId);
            _beta = _host.Services.GetRequiredKeyedService<IFileStorageService>(BetaDefinition.ModuleId);
        }

        public ValueTask DisposeAsync()
        {
            _host.Dispose();
            _client.Dispose();

            return ValueTask.CompletedTask;
        }

        [Fact]
        public async Task SaveAsync_BytesWithoutName_ReadsBackUnderGeneratedName()
        {
            var name = await _alpha.SaveAsync("hello"u8.ToArray(), ct: Ct);

            Guid.TryParse(name, out _).ShouldBeTrue();
            (await ReadAsync(_alpha, name)).ShouldBe("hello");
        }

        [Fact]
        public async Task SaveAsync_ExistingName_OverwritesContent()
        {
            await _alpha.SaveAsync("long content"u8.ToArray(), "file.txt", Ct);

            var name = await _alpha.SaveAsync("new"u8.ToArray(), "file.txt", Ct);

            name.ShouldBe("file.txt");
            (await ReadAsync(_alpha, name)).ShouldBe("new");
        }

        [Fact]
        public async Task SaveAsync_StreamNotAtStart_SavesWholeStream()
        {
            using var stream = new MemoryStream("whole"u8.ToArray());
            stream.Seek(0, SeekOrigin.End);

            var name = await _alpha.SaveAsync(stream, ct: Ct);

            (await ReadAsync(_alpha, name)).ShouldBe("whole");
        }

        [Fact]
        public async Task SaveAsync_Stream_LeavesItOpen()
        {
            using var stream = new MemoryStream("open"u8.ToArray());

            await _alpha.SaveAsync(stream, ct: Ct);

            stream.CanRead.ShouldBeTrue();
        }

        [Fact]
        public async Task SaveAsync_LargeStreamThatCannotSeek_SavesItWhole()
        {
            // Larger than a part of the upload: it is sent in several parts, its length unknown
            var bytes = RandomNumberGenerator.GetBytes(20 * 1024 * 1024);
            await using var stream = new ForwardOnlyStream(bytes);

            var name = await _alpha.SaveAsync(stream, ct: Ct);

            await using var saved = await _alpha.GetAsync(name, Ct);
            (await SHA256.HashDataAsync(saved, Ct)).ShouldBe(SHA256.HashData(bytes));
            stream.CanRead.ShouldBeTrue();
        }

        [Fact]
        public async Task SaveAsync_SameNameInTwoModules_KeepsAnObjectForEach()
        {
            await _alpha.SaveAsync("alpha"u8.ToArray(), "file.txt", Ct);
            await _beta.SaveAsync("beta"u8.ToArray(), "file.txt", Ct);

            (await ReadAsync(_alpha, "file.txt")).ShouldBe("alpha");
            (await ReadAsync(_beta, "file.txt")).ShouldBe("beta");
            (await KeysAsync()).ShouldBe(["alpha/file.txt", "beta/file.txt"], ignoreOrder: true);
        }

        [Fact]
        public async Task SaveAsync_NameWithFolders_IsTheKeyBelowTheModule()
        {
            await _alpha.SaveAsync("x"u8.ToArray(), "work/2026/a.txt", Ct);

            (await KeysAsync()).ShouldBe(["alpha/work/2026/a.txt"]);
        }

        [Fact]
        public async Task GetAsync_MissingFile_ThrowsFileNotFoundException()
        {
            await Should.ThrowAsync<FileNotFoundException>(() => _alpha.GetAsync("missing.txt", Ct));
        }

        [Fact]
        public async Task ExistsAsync_SavedAndMissingFiles_ReturnsWhetherFileExists()
        {
            var name = await _alpha.SaveAsync("x"u8.ToArray(), ct: Ct);

            (await _alpha.ExistsAsync(name, Ct)).ShouldBeTrue();
            (await _alpha.ExistsAsync("missing.txt", Ct)).ShouldBeFalse();
        }

        [Fact]
        public async Task ExistsAsync_FileOfAnotherModule_IsFalse()
        {
            await _beta.SaveAsync("x"u8.ToArray(), "file.txt", Ct);

            (await _alpha.ExistsAsync("file.txt", Ct)).ShouldBeFalse();
        }

        [Fact]
        public async Task DeleteAsync_SavedFile_RemovesIt()
        {
            var name = await _alpha.SaveAsync("x"u8.ToArray(), ct: Ct);

            await _alpha.DeleteAsync(name, Ct);

            (await KeysAsync()).ShouldBeEmpty();
        }

        [Fact]
        public async Task DeleteAsync_MissingFile_DoesNotThrow()
        {
            await Should.NotThrowAsync(() => _alpha.DeleteAsync("missing.txt", Ct));
        }

        [Theory]
        [InlineData("../beta/file.txt")]
        [InlineData("/file.txt")]
        [InlineData("sub\\file.txt")]
        [InlineData("")]
        public async Task AnyMethod_NameLeavingTheModule_ThrowsArgumentException(string name)
        {
            await _beta.SaveAsync("keep"u8.ToArray(), "file.txt", Ct);

            await Should.ThrowAsync<ArgumentException>(() => _alpha.GetAsync(name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _alpha.ExistsAsync(name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _alpha.SaveAsync("x"u8.ToArray(), name, Ct));
            await Should.ThrowAsync<ArgumentException>(() => _alpha.DeleteAsync(name, Ct));

            (await KeysAsync()).ShouldBe(["beta/file.txt"]);
        }

        [Fact]
        public async Task SaveAsync_NameLeavingTheModule_LeavesTheStreamOfTheCallerAlone()
        {
            using var stream = new MemoryStream("abc"u8.ToArray());
            stream.Seek(2, SeekOrigin.Begin);

            await Should.ThrowAsync<ArgumentException>(() => _alpha.SaveAsync(stream, "../outside.txt", Ct));

            stream.Position.ShouldBe(2);
        }

        private static async Task<string> ReadAsync(IFileStorageService storage, string name)
        {
            await using var stream = await storage.GetAsync(name, Ct);
            using var reader = new StreamReader(stream);

            return await reader.ReadToEndAsync(Ct);
        }

        private async Task<List<string>> KeysAsync()
        {
            var response = await _client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = _bucket }, Ct);

            return [.. (response.S3Objects ?? []).Select(x => x.Key)];
        }

        /// <summary>A stream like a request body: readable once, from the start, its length unknown.</summary>
        private sealed class ForwardOnlyStream(byte[] bytes) : MemoryStream(bytes)
        {
            public override bool CanSeek => false;

            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override long Seek(long offset, SeekOrigin loc) => throw new NotSupportedException();
        }
    }
}
