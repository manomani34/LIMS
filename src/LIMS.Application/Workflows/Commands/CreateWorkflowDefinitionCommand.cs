using LIMS.Application.Abstractions.Messaging;

namespace LIMS.Application.Workflows.Commands;

public sealed record CreateWorkflowDefinitionCommand(
    string Code,
    string Name,
    string? Description,
    int Version) : ICommand<Guid>;
