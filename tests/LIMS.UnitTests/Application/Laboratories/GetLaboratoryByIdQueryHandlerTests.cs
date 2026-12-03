using LIMS.Application.Laboratories.Handlers;
using LIMS.Application.Laboratories.Queries;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Laboratories;

public sealed class GetLaboratoryByIdQueryHandlerTests
{
    private const string ViewAllPermission =
        "Laboratory.Laboratories.ViewAll";

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private static Laboratory CreateLaboratory(
        string name,
        params string[] memberUserIds)
    {
        var laboratory = Laboratory.Create(
            name,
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
    public async Task HandleAsync_ReviewerWithMembership_ReturnsLaboratory()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "reviewer-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(laboratory.Id));

        Assert.NotNull(result);
        Assert.Equal(laboratory.Id, result.Id);
        Assert.Equal("Analytical Chemistry", result.Name);
        Assert.Single(result.Members);
    }

    [Fact]
    public async Task HandleAsync_ReviewerWithoutMembership_ReturnsNull()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(laboratory.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_AdminWithViewAll_ReturnsLaboratory()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(laboratory.Id));

        Assert.NotNull(result);
        Assert.Equal(laboratory.Id, result.Id);
    }

    [Fact]
    public async Task HandleAsync_UserWithoutMembershipOrViewAll_ReturnsNull()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(laboratory.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_UnauthenticatedUser_ReturnsNull()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "reviewer-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            IsAuthenticated = false,
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(laboratory.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task HandleAsync_NonExistingLaboratory_ReturnsNull()
    {
        var repository = new FakeLaboratoryRepository();

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetLaboratoryByIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoryByIdQuery(Guid.NewGuid()));

        Assert.Null(result);
    }
}
