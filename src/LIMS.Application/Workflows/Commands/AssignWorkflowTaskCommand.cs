using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record AssignWorkflowTaskCommand(
    Guid WorkflowInstanceId,
    Guid TaskId,
    string AssignedToUserId) : ICommand<bool>;
