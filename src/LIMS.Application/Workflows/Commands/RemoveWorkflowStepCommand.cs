using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record RemoveWorkflowStepCommand(
    Guid WorkflowDefinitionId,
    Guid StepId) : ICommand<bool>;
