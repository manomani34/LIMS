using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record ArchiveWorkflowDefinitionCommand(
    Guid WorkflowDefinitionId) : ICommand<bool>;
