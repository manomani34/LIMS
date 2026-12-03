using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record CompleteWorkflowTaskCommand(
    Guid WorkflowInstanceId,
    Guid TaskId,
    string? Comments) : ICommand<bool>;
