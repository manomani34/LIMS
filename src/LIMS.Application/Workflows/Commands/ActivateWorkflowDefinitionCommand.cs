using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record ActivateWorkflowDefinitionCommand(
    Guid WorkflowDefinitionId) : ICommand<bool>;
