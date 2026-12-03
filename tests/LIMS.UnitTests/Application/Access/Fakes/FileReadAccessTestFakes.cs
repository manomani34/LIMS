
using LIMS.Application.Files.Repositories;
using LIMS.Application.Results.Repositories;
using LIMS.Application.Protocols.Abstractions;
using LIMS.Application.Instruments.Repositories;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.Domain.Results;
using LIMS.Domain.Results.Enums;
using LIMS.Domain.Protocols;
using LIMS.Domain.Instruments;
using LIMS.Domain.Instruments.Enums;

namespace LIMS.UnitTests.Application.Access.Fakes;

public sealed class FakeFileReferenceRepository : IFileReferenceRepository
{
    private readonly List<FileReference> _references = [];

    public void Seed(params FileReference[] references)
    {
        _references.AddRange(references);
    }

    public Task AddAsync(
        FileReference reference,
        CancellationToken cancellationToken = default)
    {
        _references.Add(reference);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(
        Guid fileId,
        FileReferenceType referenceType,
        Guid referenceId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_references.Any(x =>
            x.FileId == fileId &&
            x.ReferenceType == referenceType &&
            x.ReferenceId == referenceId));
    }

    public Task<IReadOnlyCollection<FileReference>> GetByReferenceAsync(
        FileReferenceType referenceType,
        Guid referenceId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<FileReference> result = _references
            .Where(x =>
                x.ReferenceType == referenceType &&
                x.ReferenceId == referenceId)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyCollection<FileReference>> GetByFileIdAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<FileReference> result = _references
            .Where(x => x.FileId == fileId)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<FileReference?> GetAsync(
        Guid referenceId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _references.FirstOrDefault(x => x.Id == referenceId));
    }

    public void Remove(FileReference reference)
    {
        _references.Remove(reference);
    }
}

public sealed class FakeAnalysisResultRepository : IAnalysisResultRepository
{
    private readonly List<AnalysisResult> _results = [];

    public Task<AnalysisResult?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_results.FirstOrDefault(x => x.Id == id));
    }

    public Task<bool> ExistsByCodeAsync(
        Guid laboratoryId,
        string resultCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public Task<AnalysisResult?> GetWithDetailsAsync(
        Guid resultId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(resultId, cancellationToken);
    }

    public Task<AnalysisResult?> GetByCodeAsync(
        Guid laboratoryId,
        string resultCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<AnalysisResult?>(null);
    }

    public Task<IReadOnlyCollection<AnalysisResult>> GetByLaboratoryIdAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<AnalysisResult>>([]);
    }

    public Task<IReadOnlyCollection<AnalysisResult>> GetByExperimentIdAsync(
        Guid experimentId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<AnalysisResult>>([]);
    }

    public Task<IReadOnlyCollection<AnalysisResult>> GetBySampleIdAsync(
        Guid sampleId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<AnalysisResult>>([]);
    }

    public Task<IReadOnlyCollection<AnalysisResult>> GetByStatusAsync(
        Guid laboratoryId,
        ResultStatus status,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<AnalysisResult>>([]);
    }

    public Task AddAsync(
        AnalysisResult entity,
        CancellationToken cancellationToken = default)
    {
        _results.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(AnalysisResult entity) { }

    public void Remove(AnalysisResult entity)
    {
        _results.Remove(entity);
    }
}

public sealed class FakeProtocolRepository : IProtocolRepository
{
    private readonly List<Protocol> _protocols = [];

    public Task<Protocol?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_protocols.FirstOrDefault(x => x.Id == id));
    }

    public Task<bool> ExistsByCodeAsync(
        Guid laboratoryId,
        string protocolCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public Task<Protocol?> GetWithDetailsAsync(
        Guid protocolId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(protocolId, cancellationToken);
    }

    public Task<Protocol?> GetByCodeAsync(
        Guid laboratoryId,
        string protocolCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Protocol?>(null);
    }

    public Task<IReadOnlyCollection<Protocol>> GetByLaboratoryIdAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<Protocol>>([]);
    }

    public Task AddAsync(
        Protocol entity,
        CancellationToken cancellationToken = default)
    {
        _protocols.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Protocol entity) { }

    public void Remove(Protocol entity)
    {
        _protocols.Remove(entity);
    }
}

public sealed class FakeInstrumentRepository : IInstrumentRepository
{
    private readonly List<Instrument> _instruments = [];

    public Task<Instrument?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_instruments.FirstOrDefault(x => x.Id == id));
    }

    public Task<bool> ExistsByCodeAsync(
        Guid laboratoryId,
        string instrumentCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }

    public Task<Instrument?> GetWithDetailsAsync(
        Guid instrumentId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(instrumentId, cancellationToken);
    }

    public Task<Instrument?> GetByCodeAsync(
        Guid laboratoryId,
        string instrumentCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Instrument?>(null);
    }

    public Task<IReadOnlyCollection<Instrument>> GetByLaboratoryIdAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<Instrument>>([]);
    }

    public Task<IReadOnlyCollection<Instrument>> GetByStatusAsync(
        Guid laboratoryId,
        InstrumentStatus status,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyCollection<Instrument>>([]);
    }

    public Task AddAsync(
        Instrument entity,
        CancellationToken cancellationToken = default)
    {
        _instruments.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Instrument entity) { }

    public void Remove(Instrument entity)
    {
        _instruments.Remove(entity);
    }
}
