
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Approvals.Services;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Domain.Approvals.Enums;
using LIMS.Domain.Workflows;
using LIMS.Domain.Workflows.Enums;

namespace LIMS.Application.Workflows.Handlers;

public sealed class StartWorkflowInstanceCommandHandler
    : ICommandHandler<StartWorkflowInstanceCommand, Guid>
{
    private readonly IWorkflowDefinitionRepository _definitionRepository;
    private readonly IWorkflowInstanceRepository _instanceRepository;
    private readonly ApprovalSubjectAccess _subjectAccess;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public StartWorkflowInstanceCommandHandler(
        IWorkflowDefinitionRepository definitionRepository,
        IWorkflowInstanceRepository instanceRepository,
        ApprovalSubjectAccess subjectAccess,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _definitionRepository = definitionRepository;
        _instanceRepository = instanceRepository;
        _subjectAccess = subjectAccess;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Guid> HandleAsync(
        StartWorkflowInstanceCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

        if (!Enum.GetNames<ApprovalSubjectType>()
            .Contains(
                command.ReferenceType,
                StringComparer.OrdinalIgnoreCase) ||
            !Enum.TryParse<ApprovalSubjectType>(
                command.ReferenceType,
                true,
                out var subjectType) ||
            subjectType is ApprovalSubjectType.Workflow
                or ApprovalSubjectType.Document)
        {
            throw new ArgumentException(
                "Workflow reference type is invalid.",
                nameof(command.ReferenceType));
        }

        if (command.ReferenceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Workflow reference ID is required.",
                nameof(command.ReferenceId));
        }

        var canAccessSubject = await _subjectAccess.CanAccessAsync(
            subjectType,
            command.ReferenceId,
            cancellationToken);

        if (!canAccessSubject)
        {
            throw new UnauthorizedAccessException(
                "You cannot access the workflow reference.");
        }

        var definition = await _definitionRepository.GetWithDetailsAsync(
            command.WorkflowDefinitionId,
            cancellationToken);

        if (definition is null)
        {
            throw new KeyNotFoundException(
                "Workflow definition was not found.");
        }

        if (definition.Status != WorkflowDefinitionStatus.Active)
        {
            throw new InvalidOperationException(
                "Only active workflow definitions can be started.");
        }

        var instance = WorkflowInstance.Start(
            definition,
            subjectType.ToString(),
            command.ReferenceId,
            _currentUser.UserId,
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _instanceRepository.AddAsync(
            instance,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return instance.Id;
    }
}
