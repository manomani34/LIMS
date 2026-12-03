
using LIMS.Application.Experiments.Handlers;
using LIMS.Application.Experiments.Queries;
using LIMS.Domain.Experiments;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.Domain.Samples;
using LIMS.Domain.Samples.Enums;
using LIMS.UnitTests.Application.Access.Fakes;
using static LIMS.UnitTests.Application.Access.Fakes.FakeSampleRepository;

namespace LIMS.UnitTests.Application.Access;

public sealed class ExperimentReadAccessTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private const string ExperimentsViewAll =
        "Laboratory.Experiments.ViewAll";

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

    private static Sample CreateSample(Guid laboratoryId)
    {
        return Sample.Register(
            laboratoryId,
            $"SMP-{Guid.NewGuid():N}"[..12],
            "Test Sample",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            "creator-user",
            CreatedAt);
    }

    private static Experiment CreateExperiment(
        Guid laboratoryId,
        Guid sampleId,
        string code,
        string assignedToUserId)
    {
        var experiment = Experiment.Create(
            laboratoryId,
            sampleId,
            code,
            $"Experiment {code}",
            null,
            "creator-user",
            CreatedAt);

        experiment.AssignTo(assignedToUserId, CreatedAt);

        return experiment;
    }

    [Fact]
    public async Task GetExperimentById_Member_ReturnsExperiment()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-002");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetExperimentByIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentByIdQuery(experiment.Id));

        Assert.NotNull(result);
        Assert.Equal(experiment.Id, result.Id);
    }

    [Fact]
    public async Task GetExperimentById_NonMember_ReturnsNull()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetExperimentByIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentByIdQuery(experiment.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetExperimentById_AdminWithViewAll_ReturnsExperiment()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ExperimentsViewAll]
        };

        var handler = new GetExperimentByIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentByIdQuery(experiment.Id));

        Assert.NotNull(result);
    }

    [Fact]
    public async Task GetExperimentById_AdminWithoutViewAll_ReturnsNull()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"]
        };

        var handler = new GetExperimentByIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentByIdQuery(experiment.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetExperimentByCode_NonMember_ReturnsNull()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetExperimentByCodeQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentByCodeQuery(
                laboratory.Id,
                "EXP-001"));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetExperimentsByLaboratoryId_Member_ReturnsAllExperiments()
    {
        var laboratory = CreateLaboratory("user-001");

        var sampleOne = CreateSample(laboratory.Id);
        var sampleTwo = CreateSample(laboratory.Id);

        var firstExperiment = CreateExperiment(
            laboratory.Id,
            sampleOne.Id,
            "EXP-001",
            "user-002");

        var secondExperiment = CreateExperiment(
            laboratory.Id,
            sampleTwo.Id,
            "EXP-002",
            "user-003");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(
            firstExperiment,
            secondExperiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetExperimentsByLaboratoryIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsByLaboratoryIdQuery(laboratory.Id));

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetExperimentsByLaboratoryId_NonMember_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetExperimentsByLaboratoryIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsByLaboratoryIdQuery(laboratory.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetExperimentsBySampleId_Member_ReturnsExperiments()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-002");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(sample);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetExperimentsBySampleIdQueryHandler(
            experimentRepository,
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsBySampleIdQuery(sample.Id));

        Assert.Single(result);
    }

    [Fact]
    public async Task GetExperimentsBySampleId_NonMember_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory("user-001");
        var sample = CreateSample(laboratory.Id);

        var experiment = CreateExperiment(
            laboratory.Id,
            sample.Id,
            "EXP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(sample);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(experiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetExperimentsBySampleIdQueryHandler(
            experimentRepository,
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsBySampleIdQuery(sample.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetExperimentsByAssignedUserId_OrdinaryUser_CannotOverrideUserId()
    {
        var laboratoryOne = CreateLaboratory("user-001");
        var laboratoryTwo = CreateLaboratory("user-002");

        var sampleOne = CreateSample(laboratoryOne.Id);
        var sampleTwo = CreateSample(laboratoryOne.Id);
        var sampleThree = CreateSample(laboratoryTwo.Id);

        var assignedToCurrentUser = CreateExperiment(
            laboratoryOne.Id,
            sampleOne.Id,
            "EXP-001",
            "user-001");

        var assignedToAnotherUserInSameLab = CreateExperiment(
            laboratoryOne.Id,
            sampleTwo.Id,
            "EXP-002",
            "user-002");

        var assignedToCurrentUserInAnotherLab = CreateExperiment(
            laboratoryTwo.Id,
            sampleThree.Id,
            "EXP-003",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratoryOne, laboratoryTwo);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(
            assignedToCurrentUser,
            assignedToAnotherUserInSameLab,
            assignedToCurrentUserInAnotherLab);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetExperimentsByAssignedUserIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsByAssignedUserIdQuery("user-002"));

        Assert.Equal(
            "user-001",
            experimentRepository.LastAssignedUserId);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetExperimentsByAssignedUserId_AdminWithViewAll_CanViewAnotherUserExperiments()
    {
        var laboratoryOne = CreateLaboratory("user-001");
        var laboratoryTwo = CreateLaboratory("user-002");

        var sampleOne = CreateSample(laboratoryOne.Id);
        var sampleTwo = CreateSample(laboratoryTwo.Id);

        var firstExperiment = CreateExperiment(
            laboratoryOne.Id,
            sampleOne.Id,
            "EXP-001",
            "user-002");

        var secondExperiment = CreateExperiment(
            laboratoryTwo.Id,
            sampleTwo.Id,
            "EXP-002",
            "user-002");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratoryOne, laboratoryTwo);

        var experimentRepository = new FakeExperimentRepository();
        experimentRepository.Seed(firstExperiment, secondExperiment);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [ExperimentsViewAll]
        };

        var handler = new GetExperimentsByAssignedUserIdQueryHandler(
            experimentRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetExperimentsByAssignedUserIdQuery("user-002"));

        Assert.Equal("user-002", experimentRepository.LastAssignedUserId);
        Assert.Equal(2, result.Count);
    }
}
