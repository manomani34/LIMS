using LIMS.Application.Laboratories.Services;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class LaboratoryReadAccessTests
{
    private const string ViewAllPermission =
        "Laboratory.Laboratories.ViewAll";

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

    [Fact]
    public async Task CanViewLaboratoryAsync_Member_ReturnsTrue()
    {
        var laboratory = CreateLaboratory("user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var result = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            currentUser,
            repository,
            laboratory.Id,
            ViewAllPermission);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewLaboratoryAsync_NonMember_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var result = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            currentUser,
            repository,
            laboratory.Id,
            ViewAllPermission);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewLaboratoryAsync_AdminWithViewAll_ReturnsTrue()
    {
        var laboratory = CreateLaboratory("user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewAllPermission]
        };

        var result = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            currentUser,
            repository,
            laboratory.Id,
            ViewAllPermission);

        Assert.True(result);
    }

    [Fact]
    public async Task CanViewLaboratoryAsync_AdminWithoutViewAll_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"]
        };

        var result = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            currentUser,
            repository,
            laboratory.Id,
            ViewAllPermission);

        Assert.False(result);
    }

    [Fact]
    public async Task CanViewLaboratoryAsync_UnauthenticatedUser_ReturnsFalse()
    {
        var laboratory = CreateLaboratory("user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001",
            IsAuthenticated = false
        };

        var result = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            currentUser,
            repository,
            laboratory.Id,
            ViewAllPermission);

        Assert.False(result);
    }
}
