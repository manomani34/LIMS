using LIMS.Application.Samples.Handlers;
using LIMS.Application.Samples.Queries;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Laboratories.Enums;
using LIMS.Domain.Samples;
using LIMS.Domain.Samples.Enums;
using LIMS.UnitTests.Application.Access.Fakes;

namespace LIMS.UnitTests.Application.Access;

public sealed class SampleReadAccessTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    private const string SamplesViewAll =
        "Laboratory.Samples.ViewAll";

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

    private static Sample CreateSample(
        Guid laboratoryId,
        string code,
        string registeredBy,
        string? assignedTo = null)
    {
        var sample = Sample.Register(
            laboratoryId,
            code,
            $"Sample {code}",
            SampleType.Solid,
            SamplePriority.Normal,
            null,
            null,
            registeredBy,
            CreatedAt);

        if (assignedTo is not null)
            sample.AssignTo(assignedTo, CreatedAt);

        return sample;
    }

    [Fact]
    public async Task GetSamplesByLaboratoryId_Member_ReturnsAllSamples()
    {
        var laboratory = CreateLaboratory("user-001");

        var firstSample = CreateSample(
            laboratory.Id,
            "SMP-001",
            "user-002",
            "user-003");

        var secondSample = CreateSample(
            laboratory.Id,
            "SMP-002",
            "user-004",
            "user-005");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(firstSample, secondSample);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetSamplesByLaboratoryIdQueryHandler(
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetSamplesByLaboratoryIdQuery(laboratory.Id));

        Assert.Equal(2, result.Count);
        Assert.Contains(result, x => x.SampleCode == "SMP-001");
        Assert.Contains(result, x => x.SampleCode == "SMP-002");
    }

    [Fact]
    public async Task GetSamplesByLaboratoryId_NonMember_ReturnsEmpty()
    {
        var laboratory = CreateLaboratory("user-001");

        var sample = CreateSample(
            laboratory.Id,
            "SMP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(sample);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetSamplesByLaboratoryIdQueryHandler(
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetSamplesByLaboratoryIdQuery(laboratory.Id));

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetSampleById_NonMember_ReturnsNull()
    {
        var laboratory = CreateLaboratory("user-001");

        var sample = CreateSample(
            laboratory.Id,
            "SMP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(sample);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-002"
        };

        var handler = new GetSampleByIdQueryHandler(
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetSampleByIdQuery(sample.Id));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetSampleById_AdminWithViewAll_ReturnsSample()
    {
        var laboratory = CreateLaboratory("user-001");

        var sample = CreateSample(
            laboratory.Id,
            "SMP-001",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratory);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(sample);

        var currentUser = new FakeCurrentUser
        {
            UserId = "admin-001",
            Roles = ["Admin"],
            Permissions = [SamplesViewAll]
        };

        var handler = new GetSampleByIdQueryHandler(
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetSampleByIdQuery(sample.Id));

        Assert.NotNull(result);
        Assert.Equal(sample.Id, result.Id);
    }

    [Fact]
    public async Task GetSamplesByAssignedUserId_OrdinaryUser_CannotOverrideUserId()
    {
        var laboratoryOne = CreateLaboratory("user-001");
        var laboratoryTwo = CreateLaboratory("user-002");

        var assignedToCurrentUser = CreateSample(
            laboratoryOne.Id,
            "SMP-001",
            "user-003",
            "user-001");

        var assignedToAnotherUserInSameLab = CreateSample(
            laboratoryOne.Id,
            "SMP-002",
            "user-003",
            "user-002");

        var assignedToCurrentUserInAnotherLab = CreateSample(
            laboratoryTwo.Id,
            "SMP-003",
            "user-003",
            "user-001");

        var laboratoryRepository = new FakeLaboratoryRepository();
        laboratoryRepository.Seed(laboratoryOne, laboratoryTwo);

        var sampleRepository = new FakeSampleRepository();
        sampleRepository.Seed(
            assignedToCurrentUser,
            assignedToAnotherUserInSameLab,
            assignedToCurrentUserInAnotherLab);

        var currentUser = new FakeCurrentUser
        {
            UserId = "user-001"
        };

        var handler = new GetSamplesByAssignedUserIdQueryHandler(
            sampleRepository,
            laboratoryRepository,
            currentUser);

        var result = await handler.HandleAsync(
            new GetSamplesByAssignedUserIdQuery("user-002"));

        Assert.Equal("user-001", sampleRepository.LastAssignedUserId);
        Assert.Single(result);
        Assert.Equal("SMP-001", result.Single().SampleCode);
    }
}
