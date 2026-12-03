using LIMS.Application.Laboratories.Handlers;
using LIMS.Application.Laboratories.Queries;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Laboratories;

public sealed class GetLaboratoryByCodeQueryHandlerTests
{
    private const string ViewAllPermission =
        "Laboratory.Laboratories.ViewAll";

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private static Laboratory CreateLaboratory(
        string name,
        string code,
        params string[] memberUserIds)
    {
        var laboratory = Laboratory.Create(
            name,
            code,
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
    public async Task HandleAsync_ReviewerWithViewAllAndMembership_ReturnsLaboratory()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "LAB-001",
            "reviewer-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByCodeQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByCodeQuery("LAB-001"));

        Assert.NotNull(result);
        Assert.Equal(laboratory.Id, result.Id);
        Assert.Equal("LAB-001", result.Code);
    }

    [Fact]
    public async Task HandleAsync_ReviewerWithoutMembership_ReturnsNull()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "LAB-001",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByCodeQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByCodeQuery("LAB-001"));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_AdminWithViewAll_ReturnsLaboratory()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "LAB-001",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByCodeQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByCodeQuery("LAB-001"));

        Assert.NotNull(result);
        Assert.Equal(laboratory.Id, result.Id);
    }

    [Fact]
    public async Task HandleAsync_ReviewerWithViewPermissionAndMembership_ReturnsLaboratory()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "LAB-001",
            "reviewer-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = ["Laboratory.Laboratories.View"]
        };

        var handler = new GetLaboratoryByCodeQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByCodeQuery("LAB-001"));

        Assert.NotNull(result);
        Assert.Equal(laboratory.Id, result.Id);
    }

    [Fact]
    public async Task HandleAsync_UnauthenticatedUser_ReturnsNull()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "LAB-001",
            "reviewer-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            IsAuthenticated = false,
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByCodeQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByCodeQuery("LAB-001"));

        Assert.Null(result);
    }
}
