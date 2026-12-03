using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;
using LIMS.Domain.Workflows.Exceptions;

namespace LIMS.UnitTests.Domain.Workflows;

public sealed class WorkflowDefinitionTests
{
    private static readonly DateTime CreatedAt =
        new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static WorkflowDefinition CreateDefinition()
    {
        return WorkflowDefinition.Create(
            "SAMPLE_REVIEW",
            "Sample Review",
            "Sample review workflow",
            "test-user",
            1,
            CreatedAt);
    }

    private static Guid AddRequiredStep(
        WorkflowDefinition definition,
        int sequence = 1,
        string code = "REVIEW")
    {
        return definition.AddStep(
            sequence,
            code,
            $"Step {sequence}",
            null,
            WorkflowStepType.Review,
            true,
            false,
            null,
            null,
            CreatedAt.AddMinutes(1));
    }

    [Fact]
    public void Create_ShouldCreateDraftDefinition()
    {
        var definition = CreateDefinition();

        Assert.NotEqual(Guid.Empty, definition.Id);
        Assert.Equal("SAMPLE_REVIEW", definition.Code);
        Assert.Equal("Sample Review", definition.Name);
        Assert.Equal("test-user", definition.CreatedByUserId);
        Assert.Equal(1, definition.Version);
        Assert.Equal(WorkflowDefinitionStatus.Draft, definition.Status);
        Assert.Equal(CreatedAt, definition.CreatedAt);
        Assert.Null(definition.ActivatedAt);
        Assert.Empty(definition.Steps);
    }

    [Fact]
    public void Create_ShouldNormalizeCodeAndName()
    {
        var definition = WorkflowDefinition.Create(
            "  sample_review  ",
            "  Sample Review  ",
            "  Description  ",
            "  test-user  ",
            1,
            CreatedAt);

        Assert.Equal("SAMPLE_REVIEW", definition.Code);
        Assert.Equal("Sample Review", definition.Name);
        Assert.Equal("Description", definition.Description);
        Assert.Equal("test-user", definition.CreatedByUserId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("INVALID CODE")]
    [InlineData("CODE@123")]
    public void Create_ShouldThrow_WhenCodeIsInvalid(string code)
    {
        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowDefinition.Create(
                code,
                "Sample Review",
                null,
                "test-user",
                1,
                CreatedAt));
    }

    [Fact]
    public void Create_ShouldThrow_WhenNameIsEmpty()
    {
        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowDefinition.Create(
                "SAMPLE_REVIEW",
                " ",
                null,
                "test-user",
                1,
                CreatedAt));
    }

    [Fact]
    public void Create_ShouldThrow_WhenCreatorIsEmpty()
    {
        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowDefinition.Create(
                "SAMPLE_REVIEW",
                "Sample Review",
                null,
                " ",
                1,
                CreatedAt));
    }

    [Fact]
    public void Create_ShouldThrow_WhenVersionIsNotPositive()
    {
        Assert.Throws<WorkflowDomainException>(() =>
            WorkflowDefinition.Create(
                "SAMPLE_REVIEW",
                "Sample Review",
                null,
                "test-user",
                0,
                CreatedAt));
    }

    [Fact]
    public void AddStep_ShouldAddStepToDefinition()
    {
        var definition = CreateDefinition();

        var stepId = AddRequiredStep(definition);

        var step = Assert.Single(definition.Steps);

        Assert.Equal(stepId, step.Id);
        Assert.Equal(1, step.Sequence);
        Assert.Equal("REVIEW", step.Code);
        Assert.True(step.IsRequired);
    }

    [Fact]
    public void AddStep_ShouldKeepStepsOrderedBySequence()
    {
        var definition = CreateDefinition();

        AddRequiredStep(definition, 3, "THIRD");
        AddRequiredStep(definition, 1, "FIRST");
        AddRequiredStep(definition, 2, "SECOND");

        Assert.Equal(
            new[] { 1, 2, 3 },
            definition.Steps.Select(x => x.Sequence).ToArray());
    }

    [Fact]
    public void AddStep_ShouldThrow_WhenSequenceAlreadyExists()
    {
        var definition = CreateDefinition();

        AddRequiredStep(definition);

        Assert.Throws<WorkflowDomainException>(() =>
            AddRequiredStep(definition, 1, "ANOTHER"));
    }

    [Fact]
    public void AddStep_ShouldThrow_WhenCodeAlreadyExists()
    {
        var definition = CreateDefinition();

        AddRequiredStep(definition);

        Assert.Throws<WorkflowDomainException>(() =>
            AddRequiredStep(definition, 2, "review"));
    }

    [Fact]
    public void UpdateInformation_ShouldUpdateDraftDefinition()
    {
        var definition = CreateDefinition();
        var updatedAt = CreatedAt.AddHours(1);

        definition.UpdateInformation(
            "Updated Workflow",
            "Updated description",
            updatedAt);

        Assert.Equal("Updated Workflow", definition.Name);
        Assert.Equal("Updated description", definition.Description);
        Assert.Equal(updatedAt, definition.UpdatedAt);
    }

    [Fact]
    public void RemoveStep_ShouldRemoveExistingStep()
    {
        var definition = CreateDefinition();
        var stepId = AddRequiredStep(definition);

        definition.RemoveStep(stepId, CreatedAt.AddMinutes(2));

        Assert.Empty(definition.Steps);
    }

    [Fact]
    public void RemoveStep_ShouldThrow_WhenStepDoesNotExist()
    {
        var definition = CreateDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            definition.RemoveStep(Guid.NewGuid(), CreatedAt));
    }

    [Fact]
    public void Activate_ShouldSetActiveStatus()
    {
        var definition = CreateDefinition();
        AddRequiredStep(definition);

        var activatedAt = CreatedAt.AddHours(1);

        definition.Activate(activatedAt);

        Assert.Equal(WorkflowDefinitionStatus.Active, definition.Status);
        Assert.Equal(activatedAt, definition.ActivatedAt);
        Assert.Equal(activatedAt, definition.UpdatedAt);
    }

    [Fact]
    public void Activate_ShouldThrow_WhenDefinitionHasNoSteps()
    {
        var definition = CreateDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            definition.Activate(CreatedAt.AddHours(1)));
    }

    [Fact]
    public void Activate_ShouldThrow_WhenNoStepIsRequired()
    {
        var definition = CreateDefinition();

        definition.AddStep(
            1,
            "OPTIONAL",
            "Optional Step",
            null,
            WorkflowStepType.Task,
            false,
            false,
            null,
            null,
            CreatedAt);

        Assert.Throws<WorkflowDomainException>(() =>
            definition.Activate(CreatedAt.AddHours(1)));
    }

    [Fact]
    public void UpdateInformation_ShouldThrow_WhenDefinitionIsActive()
    {
        var definition = CreateDefinition();
        AddRequiredStep(definition);
        definition.Activate(CreatedAt.AddHours(1));

        Assert.Throws<WorkflowDomainException>(() =>
            definition.UpdateInformation(
                "Updated",
                null,
                CreatedAt.AddHours(2)));
    }

    [Fact]
    public void Deprecate_ShouldChangeStatusToDeprecated()
    {
        var definition = CreateDefinition();
        AddRequiredStep(definition);
        definition.Activate(CreatedAt.AddHours(1));

        var deprecatedAt = CreatedAt.AddHours(2);

        definition.Deprecate(deprecatedAt);

        Assert.Equal(WorkflowDefinitionStatus.Deprecated, definition.Status);
        Assert.Equal(deprecatedAt, definition.DeprecatedAt);
    }

    [Fact]
    public void Deprecate_ShouldThrow_WhenDefinitionIsNotActive()
    {
        var definition = CreateDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            definition.Deprecate(CreatedAt.AddHours(1)));
    }

    [Fact]
    public void Archive_ShouldChangeStatusToArchived()
    {
        var definition = CreateDefinition();
        AddRequiredStep(definition);
        definition.Activate(CreatedAt.AddHours(1));
        definition.Deprecate(CreatedAt.AddHours(2));

        var archivedAt = CreatedAt.AddHours(3);

        definition.Archive(archivedAt);

        Assert.Equal(WorkflowDefinitionStatus.Archived, definition.Status);
        Assert.Equal(archivedAt, definition.ArchivedAt);
    }

    [Fact]
    public void Archive_ShouldThrow_WhenDefinitionIsNotDeprecated()
    {
        var definition = CreateDefinition();

        Assert.Throws<WorkflowDomainException>(() =>
            definition.Archive(CreatedAt.AddHours(1)));
    }
}
