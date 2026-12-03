using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Protocols.DTOs;
using LIMS.Application.Protocols.Queries;

namespace LIMS.Application.Protocols.Handlers;

public sealed class GetProtocolsByLaboratoryIdQueryHandler
    : IQueryHandler<
        GetProtocolsByLaboratoryIdQuery,
        IReadOnlyCollection<ProtocolDto>>
{
    private const string ViewAllPermission = "Laboratory.Protocols.ViewAll";

    private readonly IProtocolRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetProtocolsByLaboratoryIdQueryHandler(
        IProtocolRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyCollection<ProtocolDto>> HandleAsync(
        GetProtocolsByLaboratoryIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            query.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return [];

        var protocols = await _repository.GetByLaboratoryIdAsync(
            query.LaboratoryId,
            cancellationToken);

        return protocols
            .Select(x => x.ToDto())
            .ToArray();
    }
}
