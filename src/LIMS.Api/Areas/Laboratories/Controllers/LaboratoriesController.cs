
using LIMS.Api.Areas.Laboratories.Mappings;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Laboratories.Commands;
using LIMS.Application.Laboratories.DTOs;
using LIMS.Application.Laboratories.Queries;
using LIMS.Contracts.Common;
using LIMS.Contracts.Laboratories;
using LIMS.Contracts.Laboratories.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIMS.Api.Areas.Laboratories.Controllers;

[Area("Laboratories")]
[ApiController]
[Route("api/v1/laboratories")]
[Produces("application/json")]
public sealed class LaboratoriesController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public LaboratoriesController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.Create")]
    [HttpPost]
    [ProducesResponseType(typeof(ResourceIdResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateLaboratoryRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _dispatcher.SendAsync<CreateLaboratoryCommand, Guid>(
            new CreateLaboratoryCommand(
                request.Name,
                request.Code,
                request.Description),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { laboratoryId = id },
            new ResourceIdResponse(id));
    }


    [Authorize(Policy = "Permission:Laboratory.Laboratories.ViewAll")]
    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<LaboratoryResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var results = await _dispatcher.QueryAsync<
            GetAllLaboratoriesQuery,
            IReadOnlyCollection<LaboratoryDto>>(
            new GetAllLaboratoriesQuery(),
            cancellationToken);

        return Ok(results
            .Select(laboratory => laboratory.ToResponse())
            .ToArray());
    }


    [Authorize(Policy = "Permission:Laboratory.Laboratories.View")]
    [HttpGet("{laboratoryId:guid}")]
    [ProducesResponseType(typeof(LaboratoryDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid laboratoryId,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetLaboratoryByIdQuery,
            LaboratoryDetailsDto?>(
            new GetLaboratoryByIdQuery(laboratoryId),
            cancellationToken);

        return result is null
            ? NotFound()
            : Ok(result.ToDetailsResponse());
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.View")]
    [HttpGet("by-code/{code}")]
    [ProducesResponseType(typeof(LaboratoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(
        string code,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetLaboratoryByCodeQuery,
            LaboratoryDto?>(
            new GetLaboratoryByCodeQuery(code),
            cancellationToken);

        return result is null
            ? NotFound()
            : Ok(result.ToResponse());
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.View")]
    [HttpGet("by-user/{userId}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<LaboratoryResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUser(
        string userId,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetLaboratoriesByUserIdQuery,
            IReadOnlyCollection<LaboratoryDto>>(
            new GetLaboratoriesByUserIdQuery(userId),
            cancellationToken);

        return Ok(result
            .Select(laboratory => laboratory.ToResponse())
            .ToArray());
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.Edit")]
    [HttpPut("{laboratoryId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        Guid laboratoryId,
        [FromBody] UpdateLaboratoryRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            UpdateLaboratoryInformationCommand,
            bool>(
            new UpdateLaboratoryInformationCommand(
                laboratoryId,
                request.Name,
                request.Code,
                request.Description),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.ManageMembers")]
    [HttpPost("{laboratoryId:guid}/members")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddMember(
        Guid laboratoryId,
        [FromBody] AddLaboratoryMemberRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            AddLaboratoryMemberCommand,
            bool>(
            new AddLaboratoryMemberCommand(
                laboratoryId,
                request.UserId,
                request.Role.ToDomain()),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.ManageMembers")]
    [HttpDelete("{laboratoryId:guid}/members/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(
        Guid laboratoryId,
        string userId,
        CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            RemoveLaboratoryMemberCommand,
            bool>(
            new RemoveLaboratoryMemberCommand(laboratoryId, userId),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.ManageMembers")]
    [HttpPatch("{laboratoryId:guid}/members/{userId}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeMemberRole(
    Guid laboratoryId,
    string userId,
    [FromBody] ChangeLaboratoryMemberRoleRequest request,
    CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            ChangeLaboratoryMemberRoleCommand,
            bool>(
            new ChangeLaboratoryMemberRoleCommand(
                laboratoryId,
                userId,
                request.Role.ToDomain()),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [Authorize(Policy = "Permission:Laboratory.Laboratories.ChangeStatus")]
    [HttpPatch("{laboratoryId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeStatus(
        Guid laboratoryId,
        [FromBody] ChangeLaboratoryStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            ChangeLaboratoryStatusCommand,
            bool>(
            new ChangeLaboratoryStatusCommand(
                laboratoryId,
                request.Status.ToDomain()),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }
}
