
using LIMS.Application.Abstractions.Storage;
using LIMS.Application.Files.Commands;
using LIMS.Application.Files.Handlers;
using LIMS.Application.Files.Repositories;
using LIMS.Domain.Files;
using LIMS.Domain.Files.Entities;
using LIMS.Domain.Files.Enums;
using LIMS.UnitTests.Application.Inventory.Fakes;

namespace LIMS.UnitTests.Application.Files;

public sealed class FileCommandHandlersTests
{
    private static readonly DateTimeOffset TestTime =
        new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    private static FileAsset CreateFile(
        FileStatus status = FileStatus.Available)
    {
        var file = FileAsset.Register(
            "document.pdf",
            $"files/{Guid.NewGuid():N}.pdf",
            "application/pdf",
            ".pdf",
            1024,
            new string('a', 64),
            FileCategory.General,
            "user-001",
            "Initial description",
            TestTime);

        switch (status)
        {
            case FileStatus.Available:
                file.MarkAvailable(TestTime);
                break;

            case FileStatus.Quarantined:
                file.MarkAvailable(TestTime);
                file.Quarantine("Security scan", TestTime);
                break;

            case FileStatus.Rejected:
                file.Reject("Rejected");
                break;

            case FileStatus.Deleted:
                file.Delete("admin-001", TestTime);
                break;
        }

        return file;
    }

    private static FileReference CreateReference(
        Guid? fileId = null,
        Guid? referenceId = null)
    {
        return new FileReference(
            fileId ?? Guid.NewGuid(),
            FileReferenceType.Laboratory,
            referenceId ?? Guid.NewGuid(),
            "user-001",
            "Test purpose",
            TestTime);
    }

    // -------------------------------------------------------
    // RegisterFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task RegisterFile_ValidCommand_RegistersFile()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();
        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime
        };

        var handler = new RegisterFileCommandHandler(
            repository,
            unitOfWork,
            dateTime);

        var command = new RegisterFileCommand(
            "document.pdf",
            "files/document.pdf",
            "application/pdf",
            ".pdf",
            1024,
            new string('a', 64),
            FileCategory.General,
            "user-001",
            "Test description");

        var result = await handler.HandleAsync(command);

        var file = Assert.Single(repository.Files);

        Assert.NotEqual(Guid.Empty, result);
        Assert.Equal(result, file.Id);
        Assert.Equal("document.pdf", file.OriginalFileName);
        Assert.Equal("files/document.pdf", file.StorageKey);
        Assert.Equal(FileStatus.PendingUpload, file.Status);
        Assert.Equal(TestTime, file.UploadedAt);
        Assert.Equal("Test description", file.Description);

        Assert.Equal(1, repository.AddCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task RegisterFile_DuplicateStorageKey_ThrowsException()
    {
        var repository = new FakeFileAssetRepository();
        repository.Seed(CreateFile());

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RegisterFileCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var command = new RegisterFileCommand(
            "document.pdf",
            Assert.Single(repository.Files).StorageKey,
            "application/pdf",
            ".pdf",
            1024,
            new string('a', 64),
            FileCategory.General,
            "user-001",
            null);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(command));

        Assert.Single(repository.Files);
        Assert.Equal(0, repository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // CompleteFileUploadCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task CompleteUpload_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new CompleteFileUploadCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new CompleteFileUploadCommand(Guid.NewGuid()));

        Assert.False(result);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task CompleteUpload_ValidFile_MarksFileAsAvailable()
    {
        var file = CreateFile(FileStatus.PendingUpload);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();
        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime.AddHours(1)
        };

        var handler = new CompleteFileUploadCommandHandler(
            repository,
            unitOfWork,
            dateTime);

        var result = await handler.HandleAsync(
            new CompleteFileUploadCommand(file.Id));

        Assert.True(result);
        Assert.Equal(FileStatus.Available, file.Status);
        Assert.Equal(TestTime.AddHours(1), file.AvailableAt);
        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task CompleteUpload_FileAlreadyAvailable_ThrowsDomainException()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new CompleteFileUploadCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new CompleteFileUploadCommand(file.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // QuarantineFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task QuarantineFile_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new QuarantineFileCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new QuarantineFileCommand(Guid.NewGuid(), "Malware detected"));

        Assert.False(result);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task QuarantineFile_ValidFile_ChangesStatus()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();
        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime.AddHours(2)
        };

        var handler = new QuarantineFileCommandHandler(
            repository,
            unitOfWork,
            dateTime);

        var result = await handler.HandleAsync(
            new QuarantineFileCommand(file.Id, "Malware detected"));

        Assert.True(result);
        Assert.Equal(FileStatus.Quarantined, file.Status);
        Assert.Equal("Malware detected", file.QuarantineReason);
        Assert.Equal(TestTime.AddHours(2), file.QuarantinedAt);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task QuarantineFile_FileNotAvailable_ThrowsDomainException()
    {
        var file = CreateFile(FileStatus.PendingUpload);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new QuarantineFileCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new QuarantineFileCommand(file.Id, "Security issue")));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // ReleaseFileFromQuarantineCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task ReleaseFile_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new ReleaseFileFromQuarantineCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new ReleaseFileFromQuarantineCommand(Guid.NewGuid()));

        Assert.False(result);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task ReleaseFile_QuarantinedFile_RestoresAvailability()
    {
        var file = CreateFile(FileStatus.Quarantined);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();
        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime.AddDays(1)
        };

        var handler = new ReleaseFileFromQuarantineCommandHandler(
            repository,
            unitOfWork,
            dateTime);

        var result = await handler.HandleAsync(
            new ReleaseFileFromQuarantineCommand(file.Id));

        Assert.True(result);
        Assert.Equal(FileStatus.Available, file.Status);
        Assert.Null(file.QuarantineReason);
        Assert.Null(file.QuarantinedAt);
        Assert.Equal(TestTime.AddDays(1), file.AvailableAt);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task ReleaseFile_FileIsNotQuarantined_ThrowsDomainException()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new ReleaseFileFromQuarantineCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new ReleaseFileFromQuarantineCommand(file.Id)));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // RejectFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task RejectFile_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new RejectFileCommandHandler(
            repository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new RejectFileCommand(Guid.NewGuid(), "Invalid content"));

        Assert.False(result);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task RejectFile_ValidFile_ChangesStatus()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RejectFileCommandHandler(
            repository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new RejectFileCommand(file.Id, "Invalid content"));

        Assert.True(result);
        Assert.Equal(FileStatus.Rejected, file.Status);
        Assert.Equal("Invalid content", file.RejectionReason);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task RejectFile_DeletedFile_ThrowsDomainException()
    {
        var file = CreateFile(FileStatus.Deleted);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new RejectFileCommandHandler(
            repository,
            unitOfWork);

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new RejectFileCommand(file.Id, "Invalid content")));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // DeleteFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task DeleteFile_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var storage = new FakeObjectStorage();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new DeleteFileCommandHandler(
            repository,
            storage,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new DeleteFileCommand(Guid.NewGuid(), "admin-001"));

        Assert.False(result);
        Assert.Equal(0, storage.DeleteCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task DeleteFile_ValidFile_DeletesFileAndStorageObject()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var storage = new FakeObjectStorage();
        var unitOfWork = new FakeUnitOfWork();

        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime.AddDays(2)
        };

        var handler = new DeleteFileCommandHandler(
            repository,
            storage,
            unitOfWork,
            dateTime);

        var result = await handler.HandleAsync(
            new DeleteFileCommand(file.Id, "admin-001"));

        Assert.True(result);
        Assert.Equal(FileStatus.Deleted, file.Status);
        Assert.Equal(TestTime.AddDays(2), file.DeletedAt);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
        Assert.Equal(1, storage.DeleteCallCount);
        Assert.Equal(file.StorageKey, storage.LastDeletedStorageKey);
    }

    [Fact]
    public async Task DeleteFile_EmptyDeletedByUserId_ThrowsDomainException()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var storage = new FakeObjectStorage();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new DeleteFileCommandHandler(
            repository,
            storage,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new DeleteFileCommand(file.Id, " ")));

        Assert.Equal(FileStatus.Available, file.Status);
        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
        Assert.Equal(0, storage.DeleteCallCount);
    }

    // -------------------------------------------------------
    // UpdateFileDescriptionCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task UpdateDescription_FileDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileAssetRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new UpdateFileDescriptionCommandHandler(
            repository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new UpdateFileDescriptionCommand(
                Guid.NewGuid(),
                "Updated description"));

        Assert.False(result);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateDescription_ValidFile_UpdatesDescription()
    {
        var file = CreateFile();

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new UpdateFileDescriptionCommandHandler(
            repository,
            unitOfWork);

        var result = await handler.HandleAsync(
            new UpdateFileDescriptionCommand(
                file.Id,
                "  Updated description  "));

        Assert.True(result);
        Assert.Equal("Updated description", file.Description);

        Assert.Equal(1, repository.UpdateCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateDescription_RejectedFile_ThrowsDomainException()
    {
        var file = CreateFile(FileStatus.Rejected);

        var repository = new FakeFileAssetRepository();
        repository.Seed(file);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new UpdateFileDescriptionCommandHandler(
            repository,
            unitOfWork);

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new UpdateFileDescriptionCommand(
                    file.Id,
                    "Updated description")));

        Assert.Equal(0, repository.UpdateCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // LinkFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task LinkFile_FileDoesNotExist_ThrowsDomainException()
    {
        var fileRepository = new FakeFileAssetRepository();
        var referenceRepository = new FakeFileReferenceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new LinkFileCommandHandler(
            fileRepository,
            referenceRepository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new LinkFileCommand(
                    Guid.NewGuid(),
                    FileReferenceType.Laboratory,
                    Guid.NewGuid(),
                    "user-001",
                    null)));

        Assert.Equal(0, referenceRepository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task LinkFile_FileIsNotAvailable_ThrowsDomainException()
    {
        var file = CreateFile(FileStatus.PendingUpload);

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var referenceRepository = new FakeFileReferenceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new LinkFileCommandHandler(
            fileRepository,
            referenceRepository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new LinkFileCommand(
                    file.Id,
                    FileReferenceType.Laboratory,
                    Guid.NewGuid(),
                    "user-001",
                    null)));

        Assert.Equal(0, referenceRepository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task LinkFile_ReferenceAlreadyExists_ThrowsDomainException()
    {
        var file = CreateFile();
        var referenceId = Guid.NewGuid();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var referenceRepository = new FakeFileReferenceRepository();

        referenceRepository.Seed(
            new FileReference(
                file.Id,
                FileReferenceType.Laboratory,
                referenceId,
                "user-001",
                null,
                TestTime));

        var unitOfWork = new FakeUnitOfWork();

        var handler = new LinkFileCommandHandler(
            fileRepository,
            referenceRepository,
            unitOfWork,
            new FakeDateTimeProvider());

        await Assert.ThrowsAsync<FileDomainException>(
            () => handler.HandleAsync(
                new LinkFileCommand(
                    file.Id,
                    FileReferenceType.Laboratory,
                    referenceId,
                    "user-002",
                    null)));

        Assert.Equal(0, referenceRepository.AddCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task LinkFile_ValidCommand_CreatesReference()
    {
        var file = CreateFile();
        var referenceId = Guid.NewGuid();

        var fileRepository = new FakeFileAssetRepository();
        fileRepository.Seed(file);

        var referenceRepository = new FakeFileReferenceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var dateTime = new FakeDateTimeProvider
        {
            UtcNow = TestTime.AddHours(3)
        };

        var handler = new LinkFileCommandHandler(
            fileRepository,
            referenceRepository,
            unitOfWork,
            dateTime);

        var result = await handler.HandleAsync(
            new LinkFileCommand(
                file.Id,
                FileReferenceType.Laboratory,
                referenceId,
                "user-001",
                "Research attachment"));

        var reference = Assert.Single(referenceRepository.References);

        Assert.NotEqual(Guid.Empty, result);
        Assert.Equal(result, reference.Id);
        Assert.Equal(file.Id, reference.FileId);
        Assert.Equal(FileReferenceType.Laboratory, reference.ReferenceType);
        Assert.Equal(referenceId, reference.ReferenceId);
        Assert.Equal("user-001", reference.LinkedByUserId);
        Assert.Equal("Research attachment", reference.Purpose);
        Assert.Equal(TestTime.AddHours(3), reference.LinkedAt);

        Assert.Equal(1, referenceRepository.AddCallCount);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // UnlinkFileCommandHandler
    // -------------------------------------------------------

    [Fact]
    public async Task UnlinkFile_ReferenceDoesNotExist_ReturnsFalse()
    {
        var repository = new FakeFileReferenceRepository();
        var unitOfWork = new FakeUnitOfWork();

        var handler = new UnlinkFileCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new UnlinkFileCommand(Guid.NewGuid()));

        Assert.False(result);
        Assert.Equal(0, repository.RemoveCallCount);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task UnlinkFile_ExistingReference_RemovesReference()
    {
        var reference = CreateReference();

        var repository = new FakeFileReferenceRepository();
        repository.Seed(reference);

        var unitOfWork = new FakeUnitOfWork();

        var handler = new UnlinkFileCommandHandler(
            repository,
            unitOfWork,
            new FakeDateTimeProvider());

        var result = await handler.HandleAsync(
            new UnlinkFileCommand(reference.Id));

        Assert.True(result);
        Assert.Equal(1, repository.RemoveCallCount);
        Assert.Empty(repository.References);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    // -------------------------------------------------------
    // Test Fakes
    // -------------------------------------------------------

    private sealed class FakeFileAssetRepository
        : IFileAssetRepository
    {
        private readonly List<FileAsset> _files = [];

        public IReadOnlyCollection<FileAsset> Files => _files;

        public int AddCallCount { get; private set; }

        public int UpdateCallCount { get; private set; }

        public void Seed(params FileAsset[] files)
        {
            _files.AddRange(files);
        }

        public Task AddAsync(
            FileAsset file,
            CancellationToken cancellationToken = default)
        {
            AddCallCount++;
            _files.Add(file);

            return Task.CompletedTask;
        }

        public Task<FileAsset?> GetByIdAsync(
            Guid fileId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _files.FirstOrDefault(x => x.Id == fileId));
        }

        public Task<bool> ExistsByStorageKeyAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _files.Any(x => x.StorageKey == storageKey));
        }

        public void Update(FileAsset file)
        {
            UpdateCallCount++;
        }
    }

    private sealed class FakeFileReferenceRepository
        : IFileReferenceRepository
    {
        private readonly List<FileReference> _references = [];

        public IReadOnlyCollection<FileReference> References =>
            _references;

        public int AddCallCount { get; private set; }

        public int RemoveCallCount { get; private set; }

        public void Seed(params FileReference[] references)
        {
            _references.AddRange(references);
        }

        public Task AddAsync(
            FileReference reference,
            CancellationToken cancellationToken = default)
        {
            AddCallCount++;
            _references.Add(reference);

            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(
            Guid fileId,
            FileReferenceType referenceType,
            Guid referenceId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _references.Any(x =>
                    x.FileId == fileId &&
                    x.ReferenceType == referenceType &&
                    x.ReferenceId == referenceId));
        }

        public Task<IReadOnlyCollection<FileReference>> GetByReferenceAsync(
            FileReferenceType referenceType,
            Guid referenceId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<FileReference> result =
                _references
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
            IReadOnlyCollection<FileReference> result =
                _references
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
            RemoveCallCount++;
            _references.Remove(reference);
        }
    }

    private sealed class FakeObjectStorage : IObjectStorage
    {
        public int DeleteCallCount { get; private set; }

        public string? LastDeletedStorageKey { get; private set; }

        public Task<string> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult($"files/{fileName}");
        }

        public Task<Stream?> DownloadAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Stream?>(null);
        }

        public Task DeleteAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            DeleteCallCount++;
            LastDeletedStorageKey = storageKey;

            return Task.CompletedTask;
        }
    }
}
