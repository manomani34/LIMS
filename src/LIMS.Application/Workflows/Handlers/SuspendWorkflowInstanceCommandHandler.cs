
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;

namespace LIMS.Application.Workflows.Handlers;

public sealed class SuspendWorkflowInstanceCommandHandler
    : ICommandHandler<SuspendWorkflowInstanceCommand, bool>
{
    private readonly IWorkflowInstanceRepository _instanceRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public SuspendWorkflowInstanceCommandHandler(
        IWorkflowInstanceRepository instanceRepository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _instanceRepository = instanceRepository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> HandleAsync(
        SuspendWorkflowInstanceCommand command,
        CancellationToken cancellationToken = default)
    {
        WorkflowAuthorization.RequireManager(_currentUser);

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

        instance.Suspend();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
