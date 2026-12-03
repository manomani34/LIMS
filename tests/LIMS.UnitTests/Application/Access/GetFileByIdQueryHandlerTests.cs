
using LIMS.Application.Files.Handlers;
using LIMS.Application.Files.Queries;
using LIMS.Application.Files.Repositories;
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class GetFileByIdQueryHandlerTests
{
    private const string FilesViewAllPermission =
        "Laboratory.Files.ViewAll";

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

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
            "uploader-001",
            null,
            CreatedAt);
    }

    private static FileReadAccess CreateFileReadAccess(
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
    public async Task HandleAsync_FileDoesNotExist_ReturnsNull()
    {
        var fileRepository = new FakeFileAssetRepository();

        var fileReadAccess = CreateFileReadAccess(
            new FakeCurrentUser { UserId = "user-001" },
            new FakeLaboratoryRepository(),
            new FakeFileReferenceRepository());

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            fileReadAccess);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(Guid.NewGuid()));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_UserCannotViewFile_ReturnsNull()
    {
        var file = CreateFile();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, laboratory.Id));

        var fileReadAccess = CreateFileReadAccess(
            new FakeCurrentUser { UserId = "user-002" },
            laboratories,
            references);

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            fileReadAccess);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(file.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_LaboratoryMember_ReturnsFileDto()
    {
        var file = CreateFile();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, laboratory.Id));

        var fileReadAccess = CreateFileReadAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            fileReadAccess);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(file.Id));

        Assert.NotNull(result);
    }

    [Fact]
    public async Task HandleAsync_AdminWithFilesViewAll_ReturnsFileDto()
    {
        var file = CreateFile();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var fileReadAccess = CreateFileReadAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = [FilesViewAllPermission]
            },
            new FakeLaboratoryRepository(),
            new FakeFileReferenceRepository());

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            fileReadAccess);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(file.Id));

        Assert.NotNull(result);
    }

    [Fact]
    public async Task HandleAsync_UnauthenticatedUser_ReturnsNull()
    {
        var file = CreateFile();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(file.Id, laboratory.Id));

        var fileReadAccess = CreateFileReadAccess(
            new FakeCurrentUser
            {
                UserId = "user-001",
                IsAuthenticated = false
            },
            laboratories,
            references);

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            fileReadAccess);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(file.Id));

        Assert.Null(result);
    }


    [Fact]
    public async Task HandleAsync_DeletedFile_ReturnsNull()
    {
        var file = CreateFile();
        file.Delete("admin-001", CreatedAt.AddMinutes(5));

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var access = CreateFileReadAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = [FilesViewAllPermission]
            },
            new FakeLaboratoryRepository(),
            new FakeFileReferenceRepository());

        var handler = new GetFileByIdQueryHandler(
            fileRepository,
            access);

        var result = await handler.HandleAsync(
            new GetFileByIdQuery(file.Id));

        Assert.Null(result);
    }

}
