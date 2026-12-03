
using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Application.Files.Repositories;
using LIMS.Application.Instruments.Repositories;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Laboratories.Services;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Results.Repositories;
using LIMS.Application.Samples.Interfaces;
using LIMS.Domain.Files.Enums;

namespace LIMS.Application.Files.Services;

public sealed class FileReadAccess
{
    private const string FilesViewAllPermission =
        "Laboratory.Files.ViewAll";

    private readonly ICurrentUser _currentUser;
    private readonly ILaboratoryRepository _laboratoryRepository;
    private readonly ISampleRepository _sampleRepository;
    private readonly IExperimentRepository _experimentRepository;
    private readonly IAnalysisResultRepository _resultRepository;
    private readonly IProtocolRepository _protocolRepository;
    private readonly IInstrumentRepository _instrumentRepository;
    private readonly IFileReferenceRepository _referenceRepository;

    public FileReadAccess(
        ICurrentUser currentUser,
        ILaboratoryRepository laboratoryRepository,
        ISampleRepository sampleRepository,
        IExperimentRepository experimentRepository,
        IAnalysisResultRepository resultRepository,
        IProtocolRepository protocolRepository,
        IInstrumentRepository instrumentRepository,
        IFileReferenceRepository referenceRepository)
    {
        _currentUser = currentUser;
        _laboratoryRepository = laboratoryRepository;
        _sampleRepository = sampleRepository;
        _experimentRepository = experimentRepository;
        _resultRepository = resultRepository;
        _protocolRepository = protocolRepository;
        _instrumentRepository = instrumentRepository;
        _referenceRepository = referenceRepository;
    }

    public async Task<bool> CanViewFileAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated)
            return false;

        if (LaboratoryReadAccess.CanViewAll(
                _currentUser,
                FilesViewAllPermission))
        {
            return true;
        }

        var references = await _referenceRepository.GetByFileIdAsync(
            fileId,
            cancellationToken);

        foreach (var reference in references)
        {
            if (await CanViewReferenceAsync(
                    reference.ReferenceType,
                    reference.ReferenceId,
                    cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<bool> CanViewReferenceAsync(
        FileReferenceType referenceType,
        Guid referenceId,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            referenceId == Guid.Empty)
        {
            return false;
        }

        Guid laboratoryId;
        string viewAllPermission;

        switch (referenceType)
        {
            case FileReferenceType.Laboratory:
                laboratoryId = referenceId;
                viewAllPermission = "Laboratory.Laboratories.ViewAll";
                break;

            case FileReferenceType.Sample:
                {
                    var sample = await _sampleRepository.GetWithDetailsAsync(
                        referenceId,
                        cancellationToken);

                    if (sample is null)
                        return false;

                    laboratoryId = sample.LaboratoryId;
                    viewAllPermission = "Laboratory.Samples.ViewAll";
                    break;
                }

            case FileReferenceType.Experiment:
                {
                    var experiment = await _experimentRepository.GetWithDetailsAsync(
                        referenceId,
                        cancellationToken);

                    if (experiment is null)
                        return false;

                    laboratoryId = experiment.LaboratoryId;
                    viewAllPermission = "Laboratory.Experiments.ViewAll";
                    break;
                }

            case FileReferenceType.AnalysisResult:
                {
                    var result = await _resultRepository.GetWithDetailsAsync(
                        referenceId,
                        cancellationToken);

                    if (result is null)
                        return false;

                    laboratoryId = result.LaboratoryId;
                    viewAllPermission = "Laboratory.Results.ViewAll";
                    break;
                }

            case FileReferenceType.Protocol:
                {
                    var protocol = await _protocolRepository.GetWithDetailsAsync(
                        referenceId,
                        cancellationToken);

                    if (protocol is null)
                        return false;

                    laboratoryId = protocol.LaboratoryId;
                    viewAllPermission = "Laboratory.Protocols.ViewAll";
                    break;
                }

            case FileReferenceType.Instrument:
                {
                    var instrument = await _instrumentRepository.GetWithDetailsAsync(
                        referenceId,
                        cancellationToken);

                    if (instrument is null)
                        return false;

                    laboratoryId = instrument.LaboratoryId;

                    // دسترسی سراسری فایل‌ها در ابتدای متد بررسی می‌شود.
                    // برای Instrument، دسترسی عادی بر اساس عضویت آزمایشگاه است.
                    viewAllPermission = string.Empty;
                    break;
                }

            // ExperimentRun و ResultRevision هنوز پیاده‌سازی نشده‌اند.
            default:
                return false;
        }

        if (LaboratoryReadAccess.CanViewAll(
                _currentUser,
                FilesViewAllPermission))
        {
            return true;
        }

        return await LaboratoryReadAccess.CanViewLaboratoryAsync(
            _currentUser,
            _laboratoryRepository,
            laboratoryId,
            viewAllPermission,
            cancellationToken);
    }
}
