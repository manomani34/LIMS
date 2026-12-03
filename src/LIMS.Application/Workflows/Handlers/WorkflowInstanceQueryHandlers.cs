using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Approvals.Services;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.DTOs;
using LIMS.Application.Workflows.Queries;

namespace LIMS.Application.Workflows.Handlers;

public sealed class GetWorkflowInstanceByIdQueryHandler
    : IQueryHandler<
        GetWorkflowInstanceByIdQuery,
        WorkflowInstanceDetailsDto?>
{
    private readonly IWorkflowInstanceRepository _repository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowInstanceByIdQueryHandler(
        IWorkflowInstanceRepository repository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<WorkflowInstanceDetailsDto?> HandleAsync(
        GetWorkflowInstanceByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var instance = await _repository.GetWithDetailsAsync(
            query.WorkflowInstanceId,
            cancellationToken);

        if (instance is null)
            return null;

        var canView = await WorkflowReadAccess.CanViewInstanceAsync(
            instance,
            _currentUser,
            _subjectAccess,
            cancellationToken);

        return canView
            ? instance.ToDetailsDto()
            : null;
    }
}

public sealed class GetWorkflowInstancesByReferenceQueryHandler
    : IQueryHandler<
        GetWorkflowInstancesByReferenceQuery,
        IReadOnlyCollection<WorkflowInstanceDto>>
{
    private readonly IWorkflowInstanceRepository _repository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowInstancesByReferenceQueryHandler(
        IWorkflowInstanceRepository repository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowInstanceDto>> HandleAsync(
        GetWorkflowInstancesByReferenceQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId) ||
            string.IsNullOrWhiteSpace(query.ReferenceType) ||
            query.ReferenceId == Guid.Empty)
        {
            return Array.Empty<WorkflowInstanceDto>();
        }

        var instances = await _repository.GetByReferenceAsync(
            query.ReferenceType,
            query.ReferenceId,
            cancellationToken);

        var result = new List<WorkflowInstanceDto>();

        foreach (var instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await WorkflowReadAccess.CanViewInstanceAsync(
                    instance,
                    _currentUser,
                    _subjectAccess,
                    cancellationToken))
            {
                result.Add(instance.ToDto());
            }
        }

        return result
            .OrderByDescending(x => x.StartedAt)
            .ToArray();
    }
}

public sealed class GetWorkflowInstancesByDefinitionIdQueryHandler
    : IQueryHandler<
        GetWorkflowInstancesByDefinitionIdQuery,
        IReadOnlyCollection<WorkflowInstanceDto>>
{
    private readonly IWorkflowInstanceRepository _repository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowInstancesByDefinitionIdQueryHandler(
        IWorkflowInstanceRepository repository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowInstanceDto>> HandleAsync(
        GetWorkflowInstancesByDefinitionIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId) ||
            query.WorkflowDefinitionId == Guid.Empty)
        {
            return Array.Empty<WorkflowInstanceDto>();
        }

        var instances = await _repository.GetByDefinitionIdAsync(
            query.WorkflowDefinitionId,
            cancellationToken);

        var result = new List<WorkflowInstanceDto>();

        foreach (var instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await WorkflowReadAccess.CanViewInstanceAsync(
                    instance,
                    _currentUser,
                    _subjectAccess,
                    cancellationToken))
            {
                result.Add(instance.ToDto());
            }
        }

        return result
            .OrderByDescending(x => x.StartedAt)
            .ToArray();
    }
}

public sealed class GetWorkflowInstancesByStatusQueryHandler
    : IQueryHandler<
        GetWorkflowInstancesByStatusQuery,
        IReadOnlyCollection<WorkflowInstanceDto>>
{
    private readonly IWorkflowInstanceRepository _repository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowInstancesByStatusQueryHandler(
        IWorkflowInstanceRepository repository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowInstanceDto>> HandleAsync(
        GetWorkflowInstancesByStatusQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            return Array.Empty<WorkflowInstanceDto>();
        }

        var instances = await _repository.GetByStatusAsync(
            query.Status,
            cancellationToken);

        var result = new List<WorkflowInstanceDto>();

        foreach (var instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await WorkflowReadAccess.CanViewInstanceAsync(
                    instance,
                    _currentUser,
                    _subjectAccess,
                    cancellationToken))
            {
                result.Add(instance.ToDto());
            }
        }

        return result
            .OrderByDescending(x => x.StartedAt)
            .ToArray();
    }
}

public sealed class GetWorkflowInstancesByStartedByUserIdQueryHandler
    : IQueryHandler<
        GetWorkflowInstancesByStartedByUserIdQuery,
        IReadOnlyCollection<WorkflowInstanceDto>>
{
    private readonly IWorkflowInstanceRepository _repository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;

    public GetWorkflowInstancesByStartedByUserIdQueryHandler(
        IWorkflowInstanceRepository repository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<WorkflowInstanceDto>> HandleAsync(
        GetWorkflowInstancesByStartedByUserIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId) ||
            string.IsNullOrWhiteSpace(query.UserId))
        {
            return Array.Empty<WorkflowInstanceDto>();
        }

        var isManager = WorkflowReadAccess.IsWorkflowManager(_currentUser);

        if (!isManager &&
            !string.Equals(
                query.UserId,
                _currentUser.UserId,
                StringComparison.OrdinalIgnoreCase))
        {
            return Array.Empty<WorkflowInstanceDto>();
        }

        var instances = await _repository.GetByStartedByUserIdAsync(
            query.UserId,
            cancellationToken);

        var result = new List<WorkflowInstanceDto>();

        foreach (var instance in instances)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await WorkflowReadAccess.CanViewInstanceAsync(
                    instance,
                    _currentUser,
                    _subjectAccess,
                    cancellationToken))
            {
                result.Add(instance.ToDto());
            }
        }

        return result
            .OrderByDescending(x => x.StartedAt)
            .ToArray();
    }
}
