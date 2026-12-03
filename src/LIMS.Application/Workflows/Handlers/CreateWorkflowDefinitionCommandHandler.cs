using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Application.Abstractions.Time;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Application.Workflows.Commands;
using LIMS.Domain.Workflows;

namespace LIMS.Application.Workflows.Handlers;

public sealed class CreateWorkflowDefinitionCommandHandler
    : ICommandHandler<CreateWorkflowDefinitionCommand, Guid>
{
    private readonly IWorkflowDefinitionRepository _repository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CreateWorkflowDefinitionCommandHandler(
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

    public async Task<Guid> HandleAsync(
        CreateWorkflowDefinitionCommand command,
        CancellationToken cancellationToken = default)
    {
        var userId = WorkflowAuthorization.RequireManager(_currentUser);

        if (await _repository.GetByCodeAndVersionAsync(
                command.Code,
                command.Version,
                cancellationToken) is not null)
        {
            throw new InvalidOperationException(
                "A workflow definition with this code and version already exists.");
        }

        var definition = WorkflowDefinition.Create(
            command.Code,
            command.Name,
            command.Description,
            userId,
            command.Version,
            _dateTimeProvider.UtcNow.UtcDateTime);

        await _repository.AddAsync(definition, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}
