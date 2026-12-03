
using System.Reflection;
using LIMS.Application.Abstractions.Messaging;
using LIMS.Application.Abstractions.Persistence;
using LIMS.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LIMS.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly LimsDbContext _context;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<UnitOfWork> _logger;

    private static readonly MethodInfo PublishMethod =
        typeof(UnitOfWork).GetMethod(
            nameof(PublishTypedEventAsync),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

    public UnitOfWork(
        LimsDbContext context,
        IEventPublisher eventPublisher,
        ILogger<UnitOfWork> logger)
    {
        _context = context;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        var aggregates = _context.ChangeTracker
            .Entries()
            .Select(entry => entry.Entity)
            .OfType<IDomainEventSource>()
            .Distinct()
            .ToList();

        var domainEvents = aggregates
            .SelectMany(aggregate => aggregate.DomainEvents)
            .ToList();

        _context.ChangeTracker.DetectChanges();

        foreach (var entry in _context.ChangeTracker.Entries())
        {
            _logger.LogWarning(
                "EF TRACKING DIAGNOSTIC | Entity: {EntityType} | State: {State} | Keys: {Keys}",
                entry.Metadata.ClrType.Name,
                entry.State,
                string.Join(
                    ", ",
                    entry.Properties
                        .Where(p => p.Metadata.IsPrimaryKey())
                        .Select(p => $"{p.Metadata.Name}={p.CurrentValue}")));
        }

        try
        {
            var affectedRows = await _context.SaveChangesAsync(
                cancellationToken);

            foreach (var domainEvent in domainEvents)
            {
                await PublishDomainEventAsync(
                    domainEvent,
                    cancellationToken);
            }

            foreach (var aggregate in aggregates)
            {
                aggregate.ClearDomainEvents();
            }

            return affectedRows;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            foreach (var entry in exception.Entries)
            {
                _logger.LogError(
                    "EF CONCURRENCY DIAGNOSTIC | Entity: {EntityType} | State: {State} | Keys: {Keys}",
                    entry.Metadata.ClrType.Name,
                    entry.State,
                    string.Join(
                        ", ",
                        entry.Properties
                            .Where(p => p.Metadata.IsPrimaryKey())
                            .Select(p => $"{p.Metadata.Name}={p.CurrentValue}")));
            }

            throw;
        }
    }

    private Task PublishDomainEventAsync(
        IDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var method = PublishMethod.MakeGenericMethod(
            domainEvent.GetType());

        return (Task)method.Invoke(
            this,
            [domainEvent, cancellationToken])!;
    }

    private Task PublishTypedEventAsync<TEvent>(
        TEvent domainEvent,
        CancellationToken cancellationToken)
        where TEvent : notnull
    {
        return _eventPublisher.PublishAsync(
            domainEvent,
            cancellationToken);
    }
}
