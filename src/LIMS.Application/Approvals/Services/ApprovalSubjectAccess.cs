
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Requests.Repositories;
using LIMS.Application.Results.Repositories;
using LIMS.Application.Samples.Interfaces;
using LIMS.Application.Workflows.Abstractions;
using LIMS.Domain.Approvals.Enums;

namespace LIMS.Application.Approvals.Services;

public sealed class ApprovalSubjectAccess
{
    private readonly ICurrentUser _currentUser;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ISampleRepository _sampleRepository;
    private readonly IExperimentRepository _experimentRepository;
    private readonly IProtocolRepository _protocolRepository;
    private readonly IAnalysisResultRepository _resultRepository;
    private readonly ISampleRequestRepository _sampleRequestRepository;
    private readonly IWorkflowInstanceRepository _workflowInstanceRepository;

    public ApprovalSubjectAccess(
        ICurrentUser currentUser,
        ILaboratoryRepository laboratoryRepository,
        ISampleRepository sampleRepository,
        IExperimentRepository experimentRepository,
        IProtocolRepository protocolRepository,
        IAnalysisResultRepository resultRepository,
        ISampleRequestRepository sampleRequestRepository,
        IWorkflowInstanceRepository workflowInstanceRepository)
    {
        _currentUser = currentUser;
        _laboratoryRepository = laboratoryRepository;
        _sampleRepository = sampleRepository;
        _experimentRepository = experimentRepository;
        _protocolRepository = protocolRepository;
        _resultRepository = resultRepository;
        _sampleRequestRepository = sampleRequestRepository;
        _workflowInstanceRepository = workflowInstanceRepository;
    }

    public async Task<bool> CanAccessAsync(
        ApprovalSubjectType subjectType,
        Guid subjectId,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            string.IsNullOrWhiteSpace(_currentUser.UserId) ||
            subjectId == Guid.Empty)
        {
            return false;
        }

        switch (subjectType)
        {
            case ApprovalSubjectType.Sample:
                {
                    var sample = await _sampleRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    return sample is not null &&
                        await CanAccessLaboratoryAsync(
                            sample.LaboratoryId,
                            "Laboratory.Samples.ViewAll",
                            cancellationToken);
                }

            case ApprovalSubjectType.Experiment:
                {
                    var experiment = await _experimentRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    return experiment is not null &&
                        await CanAccessLaboratoryAsync(
                            experiment.LaboratoryId,
                            "Laboratory.Experiments.ViewAll",
                            cancellationToken);
                }

            case ApprovalSubjectType.Protocol:
                {
                    var protocol = await _protocolRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    return protocol is not null &&
                        await CanAccessLaboratoryAsync(
                            protocol.LaboratoryId,
                            "Laboratory.Protocols.ViewAll",
                            cancellationToken);
                }

            case ApprovalSubjectType.AnalysisResult:
                {
                    var result = await _resultRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    return result is not null &&
                        await CanAccessLaboratoryAsync(
                            result.LaboratoryId,
                            "Laboratory.Results.ViewAll",
                            cancellationToken);
                }

            case ApprovalSubjectType.SampleRequest:
                {
                    var request = await _sampleRequestRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    if (request is null)
                        return false;

                    if (string.Equals(
                            request.RequestedByUserId,
                            _currentUser.UserId,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    if (request.LaboratoryId is not Guid laboratoryId)
                        return false;

                    return await CanAccessLaboratoryAsync(
                        laboratoryId,
                        "Laboratory.SampleRequests.ViewAll",
                        cancellationToken);
                }

            case ApprovalSubjectType.Workflow:
                {
                    var workflow = await _workflowInstanceRepository.GetWithDetailsAsync(
                        subjectId,
                        cancellationToken);

                    if (workflow is null)
                        return false;

                    return await CanAccessReferenceAsync(
                        workflow.ReferenceType,
                        workflow.ReferenceId,
                        cancellationToken);
                }

            case ApprovalSubjectType.Document:
            default:
                return false;
        }
    }

    private async Task<bool> CanAccessReferenceAsync(
        string referenceType,
        Guid referenceId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(referenceType) ||
            referenceId == Guid.Empty)
        {
            return false;
        }

        if (Enum.TryParse<ApprovalSubjectType>(
                referenceType,
                true,
                out var subjectType) &&
            subjectType != ApprovalSubjectType.Workflow)
        {
            return await CanAccessAsync(
                subjectType,
                referenceId,
                cancellationToken);
        }

        return false;
    }

    private Task<bool> CanAccessLaboratoryAsync(
        Guid laboratoryId,
        string permission,
        CancellationToken cancellationToken)
    {
        return LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            laboratoryId,
            permission,
            cancellationToken);
    }
}
