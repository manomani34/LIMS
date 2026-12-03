using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Files.DTOs;
using LIMS.Application.Files.Mapping;
using LIMS.Application.Files.Queries;
using LIMS.Application.Files.Repositories;
using LIMS.Application.Files.Services;
using LIMS.Domain.Files.Enums;

namespace LIMS.Application.Files.Handlers;

public sealed class GetFileByIdQueryHandler
    : IQueryHandler<GetFileByIdQuery, FileAssetDto?>
{
    private readonly IFileAssetRepository _repository;
    private readonly FileReadAccess _fileReadAccess;

    public GetFileByIdQueryHandler(
        IFileAssetRepository repository,
        FileReadAccess fileReadAccess)
    {
        _repository = repository;
        _fileReadAccess = fileReadAccess;
    }

    public async Task<FileAssetDto?> HandleAsync(
        GetFileByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var file = await _repository.GetByIdAsync(
            query.FileId,
            cancellationToken);

        if (file is null || file.Status == FileStatus.Deleted)
            return null;

        var canView = await _fileReadAccess.CanViewFileAsync(
            file.Id,
            cancellationToken);

        if (!canView)
            return null;

        return file.ToDto();
    }
}

public sealed class GetFilesByReferenceQueryHandler
    : IQueryHandler<
        GetFilesByReferenceQuery,
        IReadOnlyCollection<FileAssetDto>>
{
    private readonly IFileReferenceRepository _referenceRepository;
    private readonly IFileAssetRepository _fileRepository;
    private readonly FileReadAccess _fileReadAccess;

    public GetFilesByReferenceQueryHandler(
        IFileReferenceRepository referenceRepository,
        IFileAssetRepository fileRepository,
        FileReadAccess fileReadAccess)
    {
        _referenceRepository = referenceRepository;
        _fileRepository = fileRepository;
        _fileReadAccess = fileReadAccess;
    }

    public async Task<IReadOnlyCollection<FileAssetDto>> HandleAsync(
        GetFilesByReferenceQuery query,
        CancellationToken cancellationToken = default)
    {
        var canViewReference =
            await _fileReadAccess.CanViewReferenceAsync(
                query.ReferenceType,
                query.ReferenceId,
                cancellationToken);

        if (!canViewReference)
            return Array.Empty<FileAssetDto>();

        var references = await _referenceRepository.GetByReferenceAsync(
            query.ReferenceType,
            query.ReferenceId,
            cancellationToken);

        var files = new List<FileAssetDto>();

        foreach (var reference in references)
        {
            var file = await _fileRepository.GetByIdAsync(
                reference.FileId,
                cancellationToken);

            if (file is not null && file.Status != FileStatus.Deleted)
                files.Add(file.ToDto());
        }

        return files;
    }
}

public sealed class GetFileReferencesQueryHandler
    : IQueryHandler<
        GetFileReferencesQuery,
        IReadOnlyCollection<FileReferenceDto>>
{
    private readonly IFileReferenceRepository _repository;
    private readonly IFileAssetRepository _fileRepository;
    private readonly FileReadAccess _fileReadAccess;

    public GetFileReferencesQueryHandler(
        IFileReferenceRepository repository,
        IFileAssetRepository fileRepository,
        FileReadAccess fileReadAccess)
    {
        _repository = repository;
        _fileRepository = fileRepository;
        _fileReadAccess = fileReadAccess;
    }

    public async Task<IReadOnlyCollection<FileReferenceDto>> HandleAsync(
        GetFileReferencesQuery query,
        CancellationToken cancellationToken = default)
    {
        var file = await _fileRepository.GetByIdAsync(
            query.FileId,
            cancellationToken);

        if (file is null || file.Status == FileStatus.Deleted)
            return Array.Empty<FileReferenceDto>();

        var canViewFile = await _fileReadAccess.CanViewFileAsync(
            file.Id,
            cancellationToken);

        if (!canViewFile)
            return Array.Empty<FileReferenceDto>();

        var references = await _repository.GetByFileIdAsync(
            query.FileId,
            cancellationToken);

        var result = new List<FileReferenceDto>();

        foreach (var reference in references)
        {
            var canView = await _fileReadAccess.CanViewReferenceAsync(
                reference.ReferenceType,
                reference.ReferenceId,
                cancellationToken);

            if (canView)
                result.Add(reference.ToDto());
        }

        return result;
    }
}
