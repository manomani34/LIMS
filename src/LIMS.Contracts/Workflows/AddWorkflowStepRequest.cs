namespace LIMS.Contracts.Workflows;

public sealed record AddWorkflowStepRequest(
    int Sequence,
    string Code,
    string Name,
    string? Description,
    WorkflowStepTypeContract Type,
    bool IsRequired,
    bool AllowReassignment,
    int? DueAfterHours,
    string? RequiredRole);
