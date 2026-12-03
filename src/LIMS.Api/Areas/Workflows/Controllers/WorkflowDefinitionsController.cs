
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.DTOs;
using LIMS.Application.Workflows.Queries;
using LIMS.Api.Areas.Workflows.Mappings;
using LIMS.Contracts.Workflows;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIMS.Api.Areas.Workflows.Controllers;

[ApiController]
[Area("Workflows")]
[Route("api/v1/workflows/definitions")]
[Produces("application/json")]
[Authorize(Policy = "WorkflowManager")]
public sealed class WorkflowDefinitionsController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public WorkflowDefinitionsController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _dispatcher.SendAsync<
            CreateWorkflowDefinitionCommand,
            Guid>(
            new CreateWorkflowDefinitionCommand(
                request.Code,
                request.Name,
                request.Description,
                request.Version),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { workflowDefinitionId = id },
            id);
    }

    [HttpGet("{workflowDefinitionId:guid}")]
    [ProducesResponseType(
        typeof(WorkflowDefinitionDetailsResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowDefinitionByIdQuery,
            WorkflowDefinitionDetailsDto?>(
            new GetWorkflowDefinitionByIdQuery(workflowDefinitionId),
            cancellationToken);

        return result is null
            ? NotFound()
            : Ok(result.ToDetailsResponse());
    }

    [HttpGet("by-code/{code}/{version:int}")]
    [ProducesResponseType(
        typeof(WorkflowDefinitionDetailsResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCodeAndVersion(
        string code,
        int version,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowDefinitionByCodeAndVersionQuery,
            WorkflowDefinitionDetailsDto?>(
            new GetWorkflowDefinitionByCodeAndVersionQuery(code, version),
            cancellationToken);

        return result is null
            ? NotFound()
            : Ok(result.ToDetailsResponse());
    }

    [HttpGet("active")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowDefinitionResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActive(
        CancellationToken cancellationToken)
    {
        var results = await _dispatcher.QueryAsync<
            GetActiveWorkflowDefinitionsQuery,
            IReadOnlyCollection<WorkflowDefinitionDto>>(
            new GetActiveWorkflowDefinitionsQuery(),
            cancellationToken);

        return Ok(results.Select(x => x.ToResponse()).ToArray());
    }

    [HttpGet("by-status/{status}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowDefinitionResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetByStatus(
        WorkflowDefinitionStatusContract status,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status))
            return BadRequest("Invalid workflow definition status.");

        var results = await _dispatcher.QueryAsync<
            GetWorkflowDefinitionsByStatusQuery,
            IReadOnlyCollection<WorkflowDefinitionDto>>(
            new GetWorkflowDefinitionsByStatusQuery(status.ToDomain()),
            cancellationToken);

        return Ok(results.Select(x => x.ToResponse()).ToArray());
    }

    [HttpPut("{workflowDefinitionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        Guid workflowDefinitionId,
        [FromBody] UpdateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _dispatcher.SendAsync<
            UpdateWorkflowDefinitionCommand,
            bool>(
            new UpdateWorkflowDefinitionCommand(
                workflowDefinitionId,
                request.Name,
                request.Description),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [HttpPost("{workflowDefinitionId:guid}/steps")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddStep(
        Guid workflowDefinitionId,
        [FromBody] AddWorkflowStepRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Type))
            return BadRequest("Invalid workflow step type.");

        var stepId = await _dispatcher.SendAsync<
            AddWorkflowStepCommand,
            Guid>(
            new AddWorkflowStepCommand(
                workflowDefinitionId,
                request.Sequence,
                request.Code,
                request.Name,
                request.Description,
                request.Type.ToDomain(),
                request.IsRequired,
                request.AllowReassignment,
                request.DueAfterHours,
                request.RequiredRole),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { workflowDefinitionId },
            stepId);
    }

    [HttpPut("{workflowDefinitionId:guid}/steps/{stepId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStep(
        Guid workflowDefinitionId,
        Guid stepId,
        [FromBody] UpdateWorkflowStepRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Type))
            return BadRequest("Invalid workflow step type.");

        var updated = await _dispatcher.SendAsync<
            UpdateWorkflowStepCommand,
            bool>(
            new UpdateWorkflowStepCommand(
                workflowDefinitionId,
                stepId,
                request.Sequence,
                request.Code,
                request.Name,
                request.Description,
                request.Type.ToDomain(),
                request.IsRequired,
                request.AllowReassignment,
                request.DueAfterHours,
                request.RequiredRole),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{workflowDefinitionId:guid}/steps/{stepId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveStep(
        Guid workflowDefinitionId,
        Guid stepId,
        CancellationToken cancellationToken)
    {
        var removed = await _dispatcher.SendAsync<
            RemoveWorkflowStepCommand,
            bool>(
            new RemoveWorkflowStepCommand(workflowDefinitionId, stepId),
            cancellationToken);

        return removed ? NoContent() : NotFound();
    }

    [HttpPost("{workflowDefinitionId:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Activate(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken)
    {
        var activated = await _dispatcher.SendAsync<
            ActivateWorkflowDefinitionCommand,
            bool>(
            new ActivateWorkflowDefinitionCommand(workflowDefinitionId),
            cancellationToken);

        return activated ? NoContent() : NotFound();
    }

    [HttpPost("{workflowDefinitionId:guid}/deprecate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deprecate(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken)
    {
        var deprecated = await _dispatcher.SendAsync<
            DeprecateWorkflowDefinitionCommand,
            bool>(
            new DeprecateWorkflowDefinitionCommand(workflowDefinitionId),
            cancellationToken);

        return deprecated ? NoContent() : NotFound();
    }

    [HttpPost("{workflowDefinitionId:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(
        Guid workflowDefinitionId,
        CancellationToken cancellationToken)
    {
        var archived = await _dispatcher.SendAsync<
            ArchiveWorkflowDefinitionCommand,
            bool>(
            new ArchiveWorkflowDefinitionCommand(workflowDefinitionId),
            cancellationToken);

        return archived ? NoContent() : NotFound();
    }
}
