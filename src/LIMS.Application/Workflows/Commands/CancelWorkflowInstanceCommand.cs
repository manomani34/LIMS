using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record CancelWorkflowInstanceCommand(
    Guid WorkflowInstanceId,
    string? Reason) : ICommand<bool>;
