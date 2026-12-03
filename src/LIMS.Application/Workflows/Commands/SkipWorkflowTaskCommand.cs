using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record SkipWorkflowTaskCommand(
    Guid WorkflowInstanceId,
    Guid TaskId) : ICommand<bool>;
