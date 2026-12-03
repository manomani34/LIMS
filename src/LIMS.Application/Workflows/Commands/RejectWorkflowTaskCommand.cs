using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record RejectWorkflowTaskCommand(
    Guid WorkflowInstanceId,
    Guid TaskId,
    string Reason) : ICommand<bool>;
