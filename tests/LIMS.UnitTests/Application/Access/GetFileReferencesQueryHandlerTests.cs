
using LIMS.Application.Files.Handlers;
using LIMS.Application.Files.Queries;
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class GetFileReferencesQueryHandlerTests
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

    private static FileAsset CreateFile()
    {
        return FileAsset.Register(
            "test-file.txt",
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
        Guid fileId,
        Guid laboratoryId)
    {
        return new FileReference(
            fileId,
            FileReferenceType.Laboratory,
            laboratoryId,
            "user-001",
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
    public async Task HandleAsync_FileDoesNotExist_ReturnsEmptyCollection()
    {
        var files = new FakeFileAssetRepository();
        var references = new FakeFileReferenceRepository();

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            new FakeLaboratoryRepository(),
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(Guid.NewGuid()));

        Assert.Empty(result);
    }

    [Fact]
    public async Task HandleAsync_DeletedFile_ReturnsEmptyCollection()
    {
        var file = CreateFile();
        file.Delete("admin-001", CreatedAt.AddMinutes(5));

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var references = new FakeFileReferenceRepository();

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = ["Laboratory.Files.ViewAll"]
            },
            new FakeLaboratoryRepository(),
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(file.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task HandleAsync_UserCannotViewFile_ReturnsEmptyCollection()
    {
        var file = CreateFile();
        var laboratory = CreateLaboratory("user-001");

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, laboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-002" },
            laboratories,
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(file.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task HandleAsync_UserCanViewAllReferences_ReturnsAllReferences()
    {
        var file = CreateFile();

        var firstLaboratory = CreateLaboratory("user-001");
        var secondLaboratory = CreateLaboratory("user-001");

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(firstLaboratory, secondLaboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, firstLaboratory.Id),
            CreateReference(file.Id, secondLaboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(file.Id));

        Assert.Equal(2, result.Count);
        Assert.All(result, x => Assert.Equal(file.Id, x.FileId));
    }

    [Fact]
    public async Task HandleAsync_UserCanViewOnlySomeReferences_ReturnsAccessibleReferences()
    {
        var file = CreateFile();

        var accessibleLaboratory = CreateLaboratory("user-001");
        var inaccessibleLaboratory = CreateLaboratory("user-002");

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(
            accessibleLaboratory,
            inaccessibleLaboratory);

        var accessibleReference = CreateReference(
            file.Id,
            accessibleLaboratory.Id);

        var inaccessibleReference = CreateReference(
            file.Id,
            inaccessibleLaboratory.Id);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            accessibleReference,
            inaccessibleReference);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(file.Id));

        var item = Assert.Single(result);

        Assert.Equal(
            accessibleReference.Id,
            item.Id);

        Assert.Equal(
            accessibleLaboratory.Id,
            item.ReferenceId);
    }

    [Fact]
    public async Task HandleAsync_AdminWithFilesViewAll_ReturnsAllReferences()
    {
        var file = CreateFile();

        var firstLaboratory = CreateLaboratory("user-001");
        var secondLaboratory = CreateLaboratory("user-002");

        var files = new FakeFileAssetRepository();
        files.Seed(file);

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(firstLaboratory, secondLaboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, firstLaboratory.Id),
            CreateReference(file.Id, secondLaboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = ["Laboratory.Files.ViewAll"]
            },
            laboratories,
            references);

        var handler = new GetFileReferencesQueryHandler(
            references,
            files,
            access);

        var result = await handler.HandleAsync(
            new GetFileReferencesQuery(file.Id));

        Assert.Equal(2, result.Count);
    }
}
