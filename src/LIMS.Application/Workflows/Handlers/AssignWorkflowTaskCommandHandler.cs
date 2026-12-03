
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;

namespace LIMS.Application.Workflows.Handlers;

public sealed class AssignWorkflowTaskCommandHandler
    : ICommandHandler<AssignWorkflowTaskCommand, bool>
{
    private readonly IWorkflowInstanceRepository _instanceRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AssignWorkflowTaskCommandHandler(
        IWorkflowInstanceRepository instanceRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _instanceRepository = instanceRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<bool> HandleAsync(
        AssignWorkflowTaskCommand command,
        CancellationToken cancellationToken = default)
    {
        WorkflowAuthorization.RequireManager(_currentUser);

        if (command.WorkflowInstanceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Workflow instance ID is required.",
                nameof(command.WorkflowInstanceId));
        }

        if (command.TaskId == Guid.Empty)
        {
            throw new ArgumentException(
                "Workflow task ID is required.",
                nameof(command.TaskId));
        }

        if (string.IsNullOrWhiteSpace(command.AssignedToUserId))
        {
            throw new ArgumentException(
                "Assigned user ID is required.",
                nameof(command.AssignedToUserId));
        }

        var instance = await _instanceRepository.GetWithDetailsAsync(
            command.WorkflowInstanceId,
            cancellationToken);

        if (instance is null)
        {
            throw new KeyNotFoundException(
                "Workflow instance was not found.");
        }

        instance.AssignTask(
            command.TaskId,
            command.AssignedToUserId.Trim(),
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
