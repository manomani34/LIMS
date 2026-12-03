using LIMS.Application.Laboratories.Handlers;
using LIMS.Application.Laboratories.Queries;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Laboratories;

public sealed class GetLaboratoriesByUserIdQueryHandlerTests
{
    private const string ViewPermission =
        "Laboratory.Laboratories.View";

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
    public async Task HandleAsync_ReviewerWithView_ReturnsOwnLaboratories()
    {
        var ownLaboratory = CreateLaboratory(
            "Analytical Chemistry",
            "reviewer-001");

        var anotherLaboratory = CreateLaboratory(
            "Organic Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(ownLaboratory, anotherLaboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewPermission]
        };

        var handler = new GetLaboratoriesByUserIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoriesByUserIdQuery("reviewer-001"));

        var laboratory = Assert.Single(result);

        Assert.Equal(ownLaboratory.Id, laboratory.Id);
        Assert.Equal("reviewer-001", repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_ReviewerRequestsAnotherUser_ReturnsOwnLaboratories()
    {
        var ownLaboratory = CreateLaboratory(
            "Analytical Chemistry",
            "reviewer-001");

        var anotherLaboratory = CreateLaboratory(
            "Organic Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(ownLaboratory, anotherLaboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewPermission]
        };

        var handler = new GetLaboratoriesByUserIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoriesByUserIdQuery("user-002"));

        var laboratory = Assert.Single(result);

        Assert.Equal(ownLaboratory.Id, laboratory.Id);
        Assert.Equal("reviewer-001", repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_AdminWithViewAll_ReturnsRequestedUserLaboratories()
    {
        var targetLaboratory = CreateLaboratory(
            "Organic Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(targetLaboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewPermission, ViewAllPermission]
        };

        var handler = new GetLaboratoriesByUserIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoriesByUserIdQuery("user-002"));

        var laboratory = Assert.Single(result);

        Assert.Equal(targetLaboratory.Id, laboratory.Id);
        Assert.Equal("user-002", repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_UserWithoutViewPermission_ReturnsEmpty()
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

        var handler = new GetLaboratoriesByUserIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoriesByUserIdQuery("reviewer-001"));

        Assert.Empty(result);
        Assert.Null(repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_UnauthenticatedUser_ReturnsEmpty()
    {
        var repository = new FakeLaboratoryRepository();

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            IsAuthenticated = false,
            Permissions = [ViewPermission]
        };

        var handler = new GetLaboratoriesByUserIdQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetLaboratoriesByUserIdQuery("reviewer-001"));

        Assert.Empty(result);
        Assert.Null(repository.LastRequestedUserId);
    }
}
