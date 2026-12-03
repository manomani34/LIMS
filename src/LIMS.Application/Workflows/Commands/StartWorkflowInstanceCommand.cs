using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record StartWorkflowInstanceCommand(
    Guid WorkflowDefinitionId,
    string ReferenceType,
    Guid ReferenceId) : ICommand<Guid>;
