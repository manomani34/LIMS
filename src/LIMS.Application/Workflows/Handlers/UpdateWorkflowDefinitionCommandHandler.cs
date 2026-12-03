using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;

namespace LIMS.Application.Workflows.Handlers;

public sealed class UpdateWorkflowDefinitionCommandHandler
    : ICommandHandler<UpdateWorkflowDefinitionCommand, bool>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateWorkflowDefinitionCommandHandler(
        IWorkflowDefinitionRepository repository,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<bool> HandleAsync(
        UpdateWorkflowDefinitionCommand command,
        CancellationToken cancellationToken = default)
    {
        WorkflowAuthorization.RequireManager(_currentUser);

        var definition = await _repository.GetWithDetailsAsync(
            command.WorkflowDefinitionId,
            cancellationToken);

        if (definition is null)
            return false;

        definition.UpdateInformation(
            command.Name,
            command.Description,
            _dateTimeProvider.UtcNow.UtcDateTime);

        _repository.Update(definition);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
