using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Protocols.DTOs;
using LIMS.Application.Protocols.Queries;

namespace LIMS.Application.Protocols.Handlers;

public sealed class GetProtocolByIdQueryHandler
    : IQueryHandler<GetProtocolByIdQuery, ProtocolDetailsDto?>
{
    private const string ViewAllPermission = "Laboratory.Protocols.ViewAll";

    private readonly IProtocolRepository _repository;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ICurrentUser _currentUser;

    public GetProtocolByIdQueryHandler(
        IProtocolRepository repository,
        ILaboratoryRepository laboratoryRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _laboratoryRepository = laboratoryRepository;
        _currentUser = currentUser;
    }

    public async Task<ProtocolDetailsDto?> HandleAsync(
        GetProtocolByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var protocol = await _repository.GetWithDetailsAsync(
            query.ProtocolId,
            cancellationToken);

        if (protocol is null)
            return null;

        var canView = await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            protocol.LaboratoryId,
            ViewAllPermission,
            cancellationToken);

        if (!canView)
            return null;

        return protocol.ToDetailsDto();
    }
}
