using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record SuspendWorkflowInstanceCommand(
    Guid WorkflowInstanceId) : ICommand<bool>;
