using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record ResumeWorkflowInstanceCommand(
    Guid WorkflowInstanceId) : ICommand<bool>;
