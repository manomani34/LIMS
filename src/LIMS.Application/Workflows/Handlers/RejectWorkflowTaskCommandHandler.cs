
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;

namespace LIMS.Application.Workflows.Handlers;

public sealed class RejectWorkflowTaskCommandHandler
    : ICommandHandler<RejectWorkflowTaskCommand, bool>
{
    private readonly IWorkflowInstanceRepository _instanceRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RejectWorkflowTaskCommandHandler(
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
        RejectWorkflowTaskCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId))
        {
            throw new UnauthorizedAccessException(
                "Authentication is required.");
        }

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

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            throw new ArgumentException(
                "Rejection reason is required.",
                nameof(command.Reason));
        }

        var instance = await _instanceRepository.GetWithDetailsAsync(
            command.WorkflowInstanceId,
            cancellationToken);

        if (instance is null)
        {
            throw new KeyNotFoundException(
                "Workflow instance was not found.");
        }

        var task = instance.Tasks.FirstOrDefault(
            x => x.Id == command.TaskId);

        if (task is null)
        {
            throw new KeyNotFoundException(
                "Workflow task was not found.");
        }

        if (!string.IsNullOrWhiteSpace(task.RequiredRole) &&
            !_currentUser.Roles.Contains(
                task.RequiredRole,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException(
                "You do not have the required role to reject this workflow task.");
        }

        instance.RejectTask(
            command.TaskId,
            _currentUser.UserId,
            command.Reason.Trim(),
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
