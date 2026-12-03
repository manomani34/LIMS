
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class FileReadAccessTests
{
    private const string FilesViewAllPermission =
        "Laboratory.Files.ViewAll";

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private static Laboratory CreateLaboratory(
        params string[] memberUserIds)
    {
        var laboratory = Laboratory.Create(
            "Chemistry Laboratory",
            $"LAB-{Guid.NewGuid():N}"[..12],
            null,
            CreatedAt);

        foreach (var userId in memberUserIds)
        {
            laboratory.AddMember(
                userId,
                LaboratoryMemberRole.Member,
                CreatedAt);
        }

        return laboratory;
    }

    private static FileReference CreateReference(
        Guid fileId,
        FileReferenceType referenceType,
        Guid referenceId)
    {
        return new FileReference(
            fileId,
            referenceType,
            referenceId,
            "uploader-001",
            null,
            CreatedAt);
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

    [Fact]
    public async Task CanViewReferenceAsync_LaboratoryMember_ReturnsTrue()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories);

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            laboratory.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_NonMember_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-002" },
            laboratories);

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            laboratory.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_AdminWithFilesViewAll_ReturnsTrue()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = [FilesViewAllPermission]
            },
            laboratories);

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            laboratory.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_AdminWithoutFilesViewAll_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"]
            },
            laboratories);

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            laboratory.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_UnauthenticatedUser_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "user-001",
                IsAuthenticated = false
            },
            laboratories);

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            laboratory.Id);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_EmptyReferenceId_ReturnsFalse()
    {
        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            Guid.Empty);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewReferenceAsync_UnknownLaboratory_ReturnsFalse()
    {
        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var result = await access.CanViewReferenceAsync(
            FileReferenceType.Laboratory,
            Guid.NewGuid());

        Assert.False(result);
    }

    [Theory]
    [InlineData(FileReferenceType.ExperimentRun)]
    [InlineData(FileReferenceType.ResultRevision)]
    public async Task CanViewReferenceAsync_UnsupportedReferenceType_ReturnsFalse(
        FileReferenceType referenceType)
    {
        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var result = await access.CanViewReferenceAsync(
            referenceType,
            Guid.NewGuid());

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewFileAsync_FileWithoutReferences_ReturnsFalse()
    {
        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" });

        var result = await access.CanViewFileAsync(Guid.NewGuid());

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewFileAsync_UserCanViewReferencedLaboratory_ReturnsTrue()
    {
        var laboratory = CreateLaboratory("user-001");
        var fileId = Guid.NewGuid();

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(
                fileId,
                FileReferenceType.Laboratory,
                laboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var result = await access.CanViewFileAsync(fileId);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewFileAsync_UserCannotViewAnyReference_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");
        var fileId = Guid.NewGuid();

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(laboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(
                fileId,
                FileReferenceType.Laboratory,
                laboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-002" },
            laboratories,
            references);

        var result = await access.CanViewFileAsync(fileId);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewFileAsync_OneOfMultipleReferencesIsViewable_ReturnsTrue()
    {
        var accessibleLaboratory = CreateLaboratory("user-001");
        var inaccessibleLaboratory = CreateLaboratory("user-002");
        var fileId = Guid.NewGuid();

        var laboratories = new FakeLaboratoryRepository();
        laboratories.Seed(
            accessibleLaboratory,
            inaccessibleLaboratory);

        var references = new FakeFileReferenceRepository();
        references.Seed(
            CreateReference(
                fileId,
                FileReferenceType.Laboratory,
                inaccessibleLaboratory.Id),
            CreateReference(
                fileId,
                FileReferenceType.Laboratory,
                accessibleLaboratory.Id));

        var access = CreateAccess(
            new FakeCurrentUser { UserId = "user-001" },
            laboratories,
            references);

        var result = await access.CanViewFileAsync(fileId);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewFileAsync_AdminWithFilesViewAll_ReturnsTrueWithoutReferences()
    {
        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"],
                Permissions = [FilesViewAllPermission]
            });

        var result = await access.CanViewFileAsync(Guid.NewGuid());

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewFileAsync_AdminWithoutFilesViewAll_ReturnsFalseWithoutReferences()
    {
        var access = CreateAccess(
            new FakeCurrentUser
            {
                UserId = "admin-001",
                Roles = ["Admin"]
            });

        var result = await access.CanViewFileAsync(Guid.NewGuid());

        Assert.False(result);
    }
}
