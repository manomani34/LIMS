
using LIMS.Application.Files.Handlers;
using LIMS.Application.Files.Queries;
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class GetFilesByReferenceQueryHandlerTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private sealed class FakeFileAssetRepository
        : LIMS.Application.Files.Repositories.IFileAssetRepository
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

        public void Update(FileAsset file) { }
    }

    private static FileAsset CreateFile(string name)
    {
        return FileAsset.Register(
            name,
            $"files/{Guid.NewGuid():N}.txt",
            "text/plain",
            ".txt",
            100,
            new string('A', 64),
            FileCategory.General,
            "uploader-001",
            null,
            CreatedAt);
    }

    private static Laboratory CreateLaboratory(string memberUserId)
    {
        var laboratory = Laboratory.Create(
            "Chemistry Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            CreatedAt);

        laboratory.AddMember(
            memberUserId,
            LaboratoryMemberRole.Member,
            CreatedAt);

        return laboratory;
    }

    private static FileReference CreateReference(
        FileAsset file,
        Guid laboratoryId)
    {
        return new FileReference(
            file.Id,
            FileReferenceType.Laboratory,
            laboratoryId,
            "uploader-001",
            null,
            CreatedAt);
    }

    private static FileReadAccess CreateAccess(
        FakeCurrentUser user,
        FakeLaboratoryRepository laboratories,
        FakeFileReferenceRepository references)
    {
        return new FileReadAccess(
            user,
            laboratories,
            new FakeSampleRepository(),
            new FakeSampleRepository.FakeExperimentRepository(),
            new FakeAnalysisResultRepository(),
            new FakeProtocolRepository(),
            new FakeInstrumentRepository(),
            references);
    }

    [Fact]
    public async Task HandleAsync_UserCanViewReference_ReturnsFiles()
    {
        var laboratory = CreateLaboratory("user-001");
        var file1 = CreateFile("first.txt");
        var file2 = CreateFile("second.txt");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file1, laboratory.Id),
            CreateReference(file2, laboratory.Id));

        var files = new FakeFileAssetRepository();
        files.Seed(file1, file2);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFilesByReferenceQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFilesByReferenceQuery(
                FileReferenceType.Laboratory,
                laboratory.Id));

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task HandleAsync_UserCannotViewReference_ReturnsEmptyCollection()
    {
        var laboratory = CreateLaboratory("user-001");
        var file = CreateFile("private.txt");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(CreateReference(file, laboratory.Id));

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-002" },
            laboratories,
            references);

        var handler = new GetFilesByReferenceQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFilesByReferenceQuery(
                FileReferenceType.Laboratory,
                laboratory.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task HandleAsync_DeletedFiles_AreExcluded()
    {
        var laboratory = CreateLaboratory("user-001");

        var availableFile = CreateFile("available.txt");
        var deletedFile = CreateFile("deleted.txt");

        deletedFile.Delete("admin-001", CreatedAt.AddMinutes(5));

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(availableFile, laboratory.Id),
            CreateReference(deletedFile, laboratory.Id));

        var files = new FakeFileAssetRepository();
        files.Seed(availableFile, deletedFile);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFilesByReferenceQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFilesByReferenceQuery(
                FileReferenceType.Laboratory,
                laboratory.Id));

        var item = Assert.Single(result);
        Assert.Equal(availableFile.Id, item.Id);
    }

    [Fact]
    public async Task HandleAsync_MissingFiles_AreIgnored()
    {
        var laboratory = CreateLaboratory("user-001");
        var file = CreateFile("existing.txt");
        var missingFileId = Guid.NewGuid();

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file, laboratory.Id),
            new FileReference(
                missingFileId,
                FileReferenceType.Laboratory,
                laboratory.Id,
                "uploader-001",
                null,
                CreatedAt));

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFilesByReferenceQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFilesByReferenceQuery(
                FileReferenceType.Laboratory,
                laboratory.Id));

        var item = Assert.Single(result);
        Assert.Equal(file.Id, item.Id);
    }

    [Fact]
    public async Task HandleAsync_NoReferences_ReturnsEmptyCollection()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        var files = new FakeFileAssetRepository();

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFilesByReferenceQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFilesByReferenceQuery(
                FileReferenceType.Laboratory,
                laboratory.Id));

        Assert.Empty(result);
    }
}
