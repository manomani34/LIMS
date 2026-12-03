using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record UpdateWorkflowDefinitionCommand(
    Guid WorkflowDefinitionId,
    string Name,
    string? Description) : ICommand<bool>;
