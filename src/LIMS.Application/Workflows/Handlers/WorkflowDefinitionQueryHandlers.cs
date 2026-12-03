using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.DTOs;
using LIMS.Application.Workflows.Queries;

namespace LIMS.Application.Workflows.Handlers;

public sealed class GetWorkflowDefinitionByIdQueryHandler
    : IQueryHandler<
        GetWorkflowDefinitionByIdQuery,
        WorkflowDefinitionDetailsDto?>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowDefinitionByIdQueryHandler(
        IWorkflowDefinitionRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<WorkflowDefinitionDetailsDto?> HandleAsync(
        GetWorkflowDefinitionByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        WorkflowAuthorization.RequireManager(_currentUser);

        var definition = await _repository.GetWithDetailsAsync(
            query.WorkflowDefinitionId,
            cancellationToken);

        return definition?.ToDetailsDto();
    }
}

public sealed class GetWorkflowDefinitionByCodeAndVersionQueryHandler
    : IQueryHandler<
        GetWorkflowDefinitionByCodeAndVersionQuery,
        WorkflowDefinitionDetailsDto?>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowDefinitionByCodeAndVersionQueryHandler(
        IWorkflowDefinitionRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<WorkflowDefinitionDetailsDto?> HandleAsync(
        GetWorkflowDefinitionByCodeAndVersionQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        WorkflowAuthorization.RequireManager(_currentUser);

        if (string.IsNullOrWhiteSpace(query.Code) ||
            query.Version <= 0)
        {
            return null;
        }

        var definition = await _repository.GetByCodeAndVersionAsync(
            query.Code,
            query.Version,
            cancellationToken);

        return definition?.ToDetailsDto();
    }
}

public sealed class GetWorkflowDefinitionsByStatusQueryHandler
    : IQueryHandler<
        GetWorkflowDefinitionsByStatusQuery,
        IReadOnlyCollection<WorkflowDefinitionDto>>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowDefinitionsByStatusQueryHandler(
        IWorkflowDefinitionRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowDefinitionDto>> HandleAsync(
        GetWorkflowDefinitionsByStatusQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        WorkflowAuthorization.RequireManager(_currentUser);

        var definitions = await _repository.GetByStatusAsync(
            query.Status,
            cancellationToken);

        return definitions
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Version)
            .Select(x => x.ToDto())
            .ToArray();
    }
}

public sealed class GetActiveWorkflowDefinitionsQueryHandler
    : IQueryHandler<
        GetActiveWorkflowDefinitionsQuery,
        IReadOnlyCollection<WorkflowDefinitionDto>>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetActiveWorkflowDefinitionsQueryHandler(
        IWorkflowDefinitionRepository repository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowDefinitionDto>> HandleAsync(
        GetActiveWorkflowDefinitionsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        WorkflowAuthorization.RequireManager(_currentUser);

        var definitions = await _repository.GetAllActiveAsync(
            cancellationToken);

        return definitions
            .OrderBy(x => x.Code)
            .ThenByDescending(x => x.Version)
            .Select(x => x.ToDto())
            .ToArray();
    }
}
