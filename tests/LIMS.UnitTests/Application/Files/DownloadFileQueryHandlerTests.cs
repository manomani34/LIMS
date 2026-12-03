
using LIMS.Application.Abstractions.Storage;
using LIMS.Application.Files.DTOs;
using LIMS.Application.Files.Handlers;
using LIMS.Application.Files.Queries;
using LIMS.Application.Files.Repositories;
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Files;

public sealed class DownloadFileQueryHandlerTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private static FileAsset CreateFile(
        FileStatus status = FileStatus.Available)
    {
        var file = FileAsset.Register(
            "test-document.pdf",
            "files/test-document.pdf",
            "application/pdf",
            ".pdf",
            1024,
            new string('a', 64),
            FileCategory.General,
            "uploader-001",
            "Test document",
            CreatedAt);

        switch (status)
        {
            case FileStatus.Available:
                file.MarkAvailable(CreatedAt);
                break;

            case FileStatus.Quarantined:
                file.MarkAvailable(CreatedAt);
                file.Quarantine("Security scan", CreatedAt);
                break;

            case FileStatus.Rejected:
                file.Reject("Rejected file");
                break;

            case FileStatus.Deleted:
                file.Delete("admin-001", CreatedAt);
                break;
        }

        return file;
    }

    private static Laboratory CreateLaboratory(string userId)
    {
        var laboratory = Laboratory.Create(
            "Chemistry Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            CreatedAt);

        laboratory.AddMember(
            userId,
            LaboratoryMemberRole.Member,
            CreatedAt);

        return laboratory;
    }

    private static FileReadAccess CreateAccess(
        FakeCurrentUser user,
        FakeLaboratoryRepository? laboratories = null,
        FakeFileReferenceRepository? references = null)
    {
        return new FileReadAccess(
            user,
            laboratories ?? new FakeLaboratoryRepository(),
            new FakeSampleRepository(),
            new FakeSampleRepository.FakeExperimentRepository(),
            new FakeAnalysisResultRepository(),
            new FakeProtocolRepository(),
            new FakeInstrumentRepository(),
            references ?? new FakeFileReferenceRepository());
    }

    private static DownloadFileQueryHandler CreateHandler(
        FakeFileAssetRepository repository,
        FakeObjectStorage storage,
        FileReadAccess access)
    {
        return new DownloadFileQueryHandler(
            repository,
            storage,
            access);
    }

    [Fact]
    public async Task HandleAsync_FileDoesNotExist_ReturnsNull()
    {
        var repository = new FakeFileAssetRepository();
        var storage = new FakeObjectStorage();

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(Guid.NewGuid()));

        Assert.Null(result);
        Assert.Equal(0, storage.DownloadCallCount);
    }

    [Theory]
    [InlineData(FileStatus.PendingUpload)]
    [InlineData(FileStatus.Quarantined)]
    [InlineData(FileStatus.Rejected)]
    [InlineData(FileStatus.Deleted)]
    public async Task HandleAsync_FileIsNotAvailable_ReturnsNull(
        FileStatus status)
    {
        var file = CreateFile(status);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var storage = new FakeObjectStorage();

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(file.Id));

        Assert.Null(result);
        Assert.Equal(0, storage.DownloadCallCount);
    }

    [Fact]
    public async Task HandleAsync_UserCannotViewFile_ReturnsNull()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var storage = new FakeObjectStorage();

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(file.Id));

        Assert.Null(result);
        Assert.Equal(0, storage.DownloadCallCount);
    }

    [Fact]
    public async Task HandleAsync_UserCanViewFile_ReturnsDownloadDto()
    {
        var file = CreateFile();

        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            new FileReference(
                file.Id,
                FileReferenceType.Laboratory,
                laboratory.Id,
                "uploader-001",
                null,
                CreatedAt));

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var expectedStream = new MemoryStream(
            [1, 2, 3, 4, 5]);

        var storage = new FakeObjectStorage
        {
            DownloadStream = expectedStream
        };

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(file.Id));

        Assert.NotNull(result);
        Assert.Same(expectedStream, result.Content);
        Assert.Equal(file.OriginalFileName, result.FileName);
        Assert.Equal(file.ContentType, result.ContentType);
        Assert.Equal(file.SizeInBytes, result.SizeInBytes);

        Assert.Equal(1, storage.DownloadCallCount);
        Assert.Equal(file.StorageKey, storage.LastStorageKey);
    }

    [Fact]
    public async Task HandleAsync_StorageReturnsNull_ReturnsNull()
    {
        var file = CreateFile();

        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            new FileReference(
                file.Id,
                FileReferenceType.Laboratory,
                laboratory.Id,
                "uploader-001",
                null,
                CreatedAt));

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var storage = new FakeObjectStorage
        {
            DownloadStream = null
        };

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(file.Id));

        Assert.Null(result);
        Assert.Equal(1, storage.DownloadCallCount);
        Assert.Equal(file.StorageKey, storage.LastStorageKey);
    }

    [Fact]
    public async Task HandleAsync_AdminWithFilesViewAll_CanDownloadWithoutReferences()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var expectedStream = new MemoryStream([1, 2, 3]);

        var storage = new FakeObjectStorage
        {
            DownloadStream = expectedStream
        };

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = ["Laboratory.Files.ViewAll"]
            });

        var handler = CreateHandler(repository, storage, access);

        var result = await handler.HandleAsync(
            new DownloadFileQuery(file.Id));

        Assert.NotNull(result);
        Assert.Same(expectedStream, result.Content);
        Assert.Equal(file.OriginalFileName, result.FileName);
        Assert.Equal(1, storage.DownloadCallCount);
    }

    private sealed class FakeFileAssetRepository : IFileAssetRepository
    {
        private readonly List<FileAsset> _files = [];

        public void Seed(params FileAsset[] files)
        {
            _files.AddRange(files);
        }

        public Task AddAsync(
            FileAsset file,
            CancellationToken cancellationToken = default)
        {
            _files.Add(file);
            return Task.CompletedTask;
        }

        public Task<FileAsset?> GetByIdAsync(
            Guid fileId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _files.FirstOrDefault(x => x.Id == fileId));
        }

        public Task<bool> ExistsByStorageKeyAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _files.Any(x => x.StorageKey == storageKey));
        }

        public void Update(FileAsset file)
        {
        }
    }

    private sealed class FakeObjectStorage : IObjectStorage
    {
        public Stream? DownloadStream { get; set; }

        public int DownloadCallCount { get; private set; }

        public string? LastStorageKey { get; private set; }

        public Task<string> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult($"files/{fileName}");
        }

        public Task<Stream?> DownloadAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            DownloadCallCount++;
            LastStorageKey = storageKey;

            return Task.FromResult(DownloadStream);
        }

        public Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
