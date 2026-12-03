
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;

namespace LIMS.Application.Workflows.Handlers;

public sealed class CancelWorkflowInstanceCommandHandler
    : ICommandHandler<CancelWorkflowInstanceCommand, bool>
{
    private readonly IWorkflowInstanceRepository _instanceRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CancelWorkflowInstanceCommandHandler(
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
        CancelWorkflowInstanceCommand command,
        CancellationToken cancellationToken = default)
    {
        var userId = WorkflowAuthorization.RequireManager(_currentUser);

        if (command.WorkflowInstanceId == Guid.Empty)
        {
            throw new ArgumentException(
                "Workflow instance ID is required.",
                nameof(command.WorkflowInstanceId));
        }

        var instance = await _instanceRepository.GetWithDetailsAsync(
            command.WorkflowInstanceId,
            cancellationToken);

        if (instance is null)
        {
            throw new KeyNotFoundException(
                "Workflow instance was not found.");
        }

        instance.Cancel(
            userId,
            command.Reason?.Trim(),
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
