using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record DeprecateWorkflowDefinitionCommand(
    Guid WorkflowDefinitionId) : ICommand<bool>;
