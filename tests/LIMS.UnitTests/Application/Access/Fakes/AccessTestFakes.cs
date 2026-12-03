using LIMS.Application.Abstractions.Identity;
using LIMS.Application.Laboratories.Interfaces;
using LIMS.Application.Samples.Interfaces;
using LIMS.Domain.Laboratories;
using LIMS.Domain.Samples;
using LIMS.Application.Experiments.Abstractions;
using LIMS.Domain.Experiments;
using LIMS.Domain.Laboratories.Entities;

namespace LIMS.UnitTests.Application.Access.Fakes;

public sealed class FakeCurrentUser : ICurrentUser
{
    public string? UserId { get; set; }

    public string? UserName { get; set; }

    public string? Email { get; set; }

    public bool IsAuthenticated { get; set; } = true;

    public IReadOnlyCollection<string> Roles { get; set; } = [];

    public IReadOnlyCollection<string> Permissions { get; set; } = [];
}

public sealed class FakeLaboratoryRepository : ILaboratoryRepository
{
    private readonly List<Laboratory> _laboratories = [];

    public string? LastRequestedUserId { get; private set; }

    public void Seed(params Laboratory[] laboratories)
    {
        _laboratories.AddRange(laboratories);
    }

    public Task<IReadOnlyCollection<Laboratory>> GetAllAsync(
    CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Laboratory> result = _laboratories
            .OrderBy(x => x.Name)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<Laboratory?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _laboratories.FirstOrDefault(x => x.Id == id));
    }

    public Task<Laboratory?> GetWithMembersAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(laboratoryId, cancellationToken);
    }

    public Task<Laboratory?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _laboratories.FirstOrDefault(x =>
                string.Equals(
                    x.Code,
                    code,
                    StringComparison.OrdinalIgnoreCase)));
    }

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _laboratories.Any(x =>
                string.Equals(
                    x.Code,
                    code,
                    StringComparison.OrdinalIgnoreCase)));
    }

    public Task<IReadOnlyCollection<Laboratory>> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        LastRequestedUserId = userId;

        IReadOnlyCollection<Laboratory> result = _laboratories
            .Where(x => x.Members.Any(member =>
                string.Equals(
                    member.UserId,
                    userId,
                    StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        return Task.FromResult(result);
    }

    public void AddMember(LaboratoryMember member)
    {
        ArgumentNullException.ThrowIfNull(member);
    }

    public Task AddAsync(
        Laboratory entity,
        CancellationToken cancellationToken = default)
    {
        _laboratories.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Laboratory entity)
    {
    }

    public void Remove(Laboratory entity)
    {
        _laboratories.Remove(entity);
    }
}

public sealed class FakeSampleRepository : ISampleRepository
{
    private readonly List<Sample> _samples = [];

    public string? LastAssignedUserId { get; private set; }

    public void Seed(params Sample[] samples)
    {
        _samples.AddRange(samples);
    }

    public Task<Sample?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _samples.FirstOrDefault(x => x.Id == id));
    }

    public Task<Sample?> GetWithDetailsAsync(
        Guid sampleId,
        CancellationToken cancellationToken = default)
    {
        return GetByIdAsync(sampleId, cancellationToken);
    }

    public Task<Sample?> GetByCodeAsync(
        Guid laboratoryId,
        string sampleCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _samples.FirstOrDefault(x =>
                x.LaboratoryId == laboratoryId &&
                string.Equals(
                    x.SampleCode,
                    sampleCode,
                    StringComparison.OrdinalIgnoreCase)));
    }

    public Task<bool> ExistsByCodeAsync(
        Guid laboratoryId,
        string sampleCode,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            _samples.Any(x =>
                x.LaboratoryId == laboratoryId &&
                string.Equals(
                    x.SampleCode,
                    sampleCode,
                    StringComparison.OrdinalIgnoreCase)));
    }

    public Task<IReadOnlyCollection<Sample>> GetByLaboratoryIdAsync(
        Guid laboratoryId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Sample> result = _samples
            .Where(x => x.LaboratoryId == laboratoryId)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<IReadOnlyCollection<Sample>> GetByAssignedUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        LastAssignedUserId = userId;

        IReadOnlyCollection<Sample> result = _samples
            .Where(x => string.Equals(
                x.AssignedToUserId,
                userId,
                StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return Task.FromResult(result);
    }

    public Task AddAsync(
        Sample entity,
        CancellationToken cancellationToken = default)
    {
        _samples.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(Sample entity)
    {
    }

    public void Remove(Sample entity)
    {
        _samples.Remove(entity);
    }


    public sealed class FakeExperimentRepository : IExperimentRepository
    {
        private readonly List<Experiment> _experiments = [];

        public string? LastAssignedUserId { get; private set; }

        public void Seed(params Experiment[] experiments)
        {
            _experiments.AddRange(experiments);
        }

        public Task<Experiment?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _experiments.FirstOrDefault(x => x.Id == id));
        }

        public Task<Experiment?> GetWithDetailsAsync(
            Guid experimentId,
            CancellationToken cancellationToken = default)
        {
            return GetByIdAsync(experimentId, cancellationToken);
        }

        public Task<Experiment?> GetByCodeAsync(
            Guid laboratoryId,
            string experimentCode,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _experiments.FirstOrDefault(x =>
                    x.LaboratoryId == laboratoryId &&
                    string.Equals(
                        x.ExperimentCode,
                        experimentCode,
                        StringComparison.OrdinalIgnoreCase)));
        }

        public Task<bool> ExistsByCodeAsync(
            Guid laboratoryId,
            string experimentCode,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _experiments.Any(x =>
                    x.LaboratoryId == laboratoryId &&
                    string.Equals(
                        x.ExperimentCode,
                        experimentCode,
                        StringComparison.OrdinalIgnoreCase)));
        }

        public Task<IReadOnlyCollection<Experiment>> GetByLaboratoryIdAsync(
            Guid laboratoryId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<Experiment> result = _experiments
                .Where(x => x.LaboratoryId == laboratoryId)
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<Experiment>> GetBySampleIdAsync(
            Guid sampleId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyCollection<Experiment> result = _experiments
                .Where(x => x.SampleId == sampleId)
                .ToArray();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<Experiment>> GetByAssignedUserIdAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            LastAssignedUserId = userId;

            IReadOnlyCollection<Experiment> result = _experiments
                .Where(x => string.Equals(
                    x.AssignedToUserId,
                    userId,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return Task.FromResult(result);
        }

        public Task AddAsync(
            Experiment entity,
            CancellationToken cancellationToken = default)
        {
            _experiments.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(Experiment entity)
        {
        }

        public void Remove(Experiment entity)
        {
            _experiments.Remove(entity);
        }
    }

}
