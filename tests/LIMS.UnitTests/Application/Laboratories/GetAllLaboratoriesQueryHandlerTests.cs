using LIMS.Application.Laboratories.Handlers;
using LIMS.Application.Laboratories.Queries;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Laboratories;

public sealed class GetAllLaboratoriesQueryHandlerTests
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
    public async Task HandleAsync_AdminWithViewAll_ReturnsAllLaboratories()
    {
        var firstLaboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-001");

        var secondLaboratory = CreateLaboratory(
            "Organic Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();

        repository.Seed(
            firstLaboratory,
            secondLaboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetAllLaboratoriesQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetAllLaboratoriesQuery());

        Assert.Equal(2, result.Count);

        Assert.Contains(
            result,
            x => x.Id == firstLaboratory.Id);

        Assert.Contains(
            result,
            x => x.Id == secondLaboratory.Id);

        Assert.Null(repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_ReviewerWithViewAll_ReturnsOnlyMemberLaboratories()
    {
        var reviewerLaboratory = CreateLaboratory(
            "Analytical Chemistry",
            "reviewer-001");

        var anotherLaboratory = CreateLaboratory(
            "Organic Chemistry",
            "user-002");

        var repository = new FakeLaboratoryRepository();

        repository.Seed(
            reviewerLaboratory,
            anotherLaboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "reviewer-001",
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetAllLaboratoriesQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetAllLaboratoriesQuery());

        var laboratory = Assert.Single(result);

        Assert.Equal(reviewerLaboratory.Id, laboratory.Id);
        Assert.Equal(
            "reviewer-001",
            repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_UserWithoutPermission_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetAllLaboratoriesQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetAllLaboratoriesQuery());

        Assert.Empty(result);
        Assert.Null(repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_UnauthenticatedUser_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001",
            IsAuthenticated = false,
            Permissions = [ViewAllPermission]
        };

        var handler = new GetAllLaboratoriesQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetAllLaboratoriesQuery());

        Assert.Empty(result);
        Assert.Null(repository.LastRequestedUserId);
    }

    [Fact]
    public async Task HandleAsync_AuthenticatedUserWithoutUserId_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory(
            "Analytical Chemistry",
            "user-001");

        var repository = new FakeLaboratoryRepository();
        repository.Seed(laboratory);

        var currentUser = new FakeCurrentUser
        {
            UserId = null,
            Roles = ["Reviewer"],
            Permissions = [ViewAllPermission]
        };

        var handler = new GetAllLaboratoriesQueryHandler(
            repository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetAllLaboratoriesQuery());

        Assert.Empty(result);
        Assert.Null(repository.LastRequestedUserId);
    }
}
