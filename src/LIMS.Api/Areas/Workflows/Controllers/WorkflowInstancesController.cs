
using LIMS.Api.Areas.Workflows.Mappings;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Workflows.Commands;
using LIMS.Application.Workflows.DTOs;
using LIMS.Application.Workflows.Queries;
using LIMS.Contracts.Workflows;
using LIMS.Domain.Workflows.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIMS.Api.Areas.Workflows.Controllers;

[ApiController]
[Area("Workflows")]
[Route("api/v1/workflows/instances")]
[Produces("application/json")]
[Authorize]
public sealed class WorkflowInstancesController : ControllerBase
{
    private readonly IDispatcher _dispatcher;

    public WorkflowInstancesController(IDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(
        [FromQuery] Guid workflowDefinitionId,
        [FromBody] StartWorkflowInstanceRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _dispatcher.SendAsync<
            StartWorkflowInstanceCommand,
            Guid>(
                new StartWorkflowInstanceCommand(
                    workflowDefinitionId,
                    request.ReferenceType,
                    request.ReferenceId),
                cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { workflowInstanceId = id },
            id);
    }

    [HttpGet("{workflowInstanceId:guid}")]
    [ProducesResponseType(
        typeof(WorkflowInstanceDetailsResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkflowInstanceDetailsResponse>> GetById(
        Guid workflowInstanceId,
        CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowInstanceByIdQuery,
            WorkflowInstanceDetailsDto?>(
                new GetWorkflowInstanceByIdQuery(workflowInstanceId),
                cancellationToken);

        if (result is null)
            return NotFound();

        return Ok(result.ToDetailsResponse());
    }

    [HttpGet("by-reference/{referenceType}/{referenceId:guid}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowInstanceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowInstanceResponse>>>
        GetByReference(
            string referenceType,
            Guid referenceId,
            CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowInstancesByReferenceQuery,
            IReadOnlyCollection<WorkflowInstanceDto>>(
                new GetWorkflowInstancesByReferenceQuery(
                    referenceType,
                    referenceId),
                cancellationToken);

        return Ok(result.Select(x => x.ToResponse()).ToArray());
    }

    [HttpGet("by-definition/{workflowDefinitionId:guid}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowInstanceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowInstanceResponse>>>
        GetByDefinition(
            Guid workflowDefinitionId,
            CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowInstancesByDefinitionIdQuery,
            IReadOnlyCollection<WorkflowInstanceDto>>(
                new GetWorkflowInstancesByDefinitionIdQuery(
                    workflowDefinitionId),
                cancellationToken);

        return Ok(result.Select(x => x.ToResponse()).ToArray());
    }

    [HttpGet("by-status/{status}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowInstanceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowInstanceResponse>>>
        GetByStatus(
            WorkflowInstanceStatusContract status,
            CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status))
        {
            return BadRequest(new
            {
                Message = "Workflow instance status is invalid."
            });
        }

        var domainStatus = (WorkflowInstanceStatus)status;

        var result = await _dispatcher.QueryAsync<
            GetWorkflowInstancesByStatusQuery,
            IReadOnlyCollection<WorkflowInstanceDto>>(
                new GetWorkflowInstancesByStatusQuery(domainStatus),
                cancellationToken);

        return Ok(result.Select(x => x.ToResponse()).ToArray());
    }

    [HttpGet("by-user/{userId}")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<WorkflowInstanceResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyCollection<WorkflowInstanceResponse>>>
        GetByStartedByUser(
            string userId,
            CancellationToken cancellationToken)
    {
        var result = await _dispatcher.QueryAsync<
            GetWorkflowInstancesByStartedByUserIdQuery,
            IReadOnlyCollection<WorkflowInstanceDto>>(
                new GetWorkflowInstancesByStartedByUserIdQuery(userId),
                cancellationToken);

        return Ok(result.Select(x => x.ToResponse()).ToArray());
    }

    [HttpPost("{workflowInstanceId:guid}/cancel")]
    [Authorize(Policy = "WorkflowManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        Guid workflowInstanceId,
        [FromBody] CancelWorkflowInstanceRequest request,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            CancelWorkflowInstanceCommand,
            bool>(
                new CancelWorkflowInstanceCommand(
                    workflowInstanceId,
                    request.Reason),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/tasks/{taskId:guid}/assign")]
    [Authorize(Policy = "WorkflowManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignTask(
        Guid workflowInstanceId,
        Guid taskId,
        [FromBody] AssignWorkflowTaskRequest request,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            AssignWorkflowTaskCommand,
            bool>(
                new AssignWorkflowTaskCommand(
                    workflowInstanceId,
                    taskId,
                    request.AssignedToUserId),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/tasks/{taskId:guid}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> StartTask(
        Guid workflowInstanceId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            StartWorkflowTaskCommand,
            bool>(
                new StartWorkflowTaskCommand(
                    workflowInstanceId,
                    taskId),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/tasks/{taskId:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CompleteTask(
        Guid workflowInstanceId,
        Guid taskId,
        [FromBody] CompleteWorkflowTaskRequest request,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            CompleteWorkflowTaskCommand,
            bool>(
                new CompleteWorkflowTaskCommand(
                    workflowInstanceId,
                    taskId,
                    request.Comments),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/tasks/{taskId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectTask(
        Guid workflowInstanceId,
        Guid taskId,
        [FromBody] RejectWorkflowTaskRequest request,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            RejectWorkflowTaskCommand,
            bool>(
                new RejectWorkflowTaskCommand(
                    workflowInstanceId,
                    taskId,
                    request.Reason),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/tasks/{taskId:guid}/skip")]
    [Authorize(Policy = "WorkflowManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SkipTask(
        Guid workflowInstanceId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            SkipWorkflowTaskCommand,
            bool>(
                new SkipWorkflowTaskCommand(
                    workflowInstanceId,
                    taskId),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/suspend")]
    [Authorize(Policy = "WorkflowManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Suspend(
        Guid workflowInstanceId,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            SuspendWorkflowInstanceCommand,
            bool>(
                new SuspendWorkflowInstanceCommand(workflowInstanceId),
                cancellationToken);

        return NoContent();
    }

    [HttpPost("{workflowInstanceId:guid}/resume")]
    [Authorize(Policy = "WorkflowManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resume(
        Guid workflowInstanceId,
        CancellationToken cancellationToken)
    {
        await _dispatcher.SendAsync<
            ResumeWorkflowInstanceCommand,
            bool>(
                new ResumeWorkflowInstanceCommand(workflowInstanceId),
                cancellationToken);

        return NoContent();
    }
}
