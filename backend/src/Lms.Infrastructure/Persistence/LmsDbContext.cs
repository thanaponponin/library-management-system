using System.Text.Json;
using System.Text.Json.Serialization;
using Lms.Application.Abstractions.Persistence;
using Lms.Application.Abstractions.Security;
using Lms.Application.Common.Exceptions;
using Lms.Domain.Common;
using Lms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lms.Infrastructure.Persistence;

public class LmsDbContext(DbContextOptions<LmsDbContext> options, ICurrentUser currentUser, TimeProvider clock)
    : DbContext(options), IUnitOfWork
{
    /// <summary>Properties never written to the audit trail.</summary>
    private static readonly HashSet<string> AuditExcludedProperties =
        [nameof(User.PasswordHash), nameof(Book.ConcurrencyStamp), nameof(Entity.CreatedAt), nameof(Entity.UpdatedAt)];

    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Shelf> Shelves => Set<Shelf>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    private static readonly JsonSerializerOptions AuditJsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LmsDbContext).Assembly);

    /// <summary>All timestamps are stored as UTC; mark them as UTC when read so clients get an unambiguous "Z" suffix.</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v : v.Value.ToUniversalTime()) : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

    /// <summary>
    /// Stamps timestamps, writes the audit trail for every change, and translates EF concurrency
    /// failures into an application exception. Data and its audit records commit in one transaction.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        var pending = CollectAuditEntries();
        if (pending.Count == 0) return await SaveWithConcurrencyCheckAsync(cancellationToken);

        var ownTransaction = Database.CurrentTransaction is null && Database.IsRelational()
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var result = await SaveWithConcurrencyCheckAsync(cancellationToken);
            // Keys of inserted rows are only known after the first save.
            AuditLogs.AddRange(pending.Select(p => p.ToAuditLog(now, currentUser)));
            await base.SaveChangesAsync(cancellationToken);
            if (ownTransaction is not null) await ownTransaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            if (ownTransaction is not null) await ownTransaction.DisposeAsync();
        }
    }

    private async Task<int> SaveWithConcurrencyCheckAsync(CancellationToken ct)
    {
        try
        {
            return await base.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(
                "The record was changed by someone else at the same time. Please reload and try again.", ex);
        }
    }

    private List<PendingAudit> CollectAuditEntries() =>
        ChangeTracker.Entries()
            .Where(e => e.Entity is not AuditLog && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => new PendingAudit(e, ResolveAction(e), DescribeChanges(e)))
            .Where(p => p.Changes is not null || p.Action != "Updated")
            .ToList();

    private static string ResolveAction(EntityEntry e) => e.State switch
    {
        EntityState.Added => "Created",
        EntityState.Deleted => "Deleted",
        // Soft delete is an update of IsDeleted to true; record it as what it means.
        _ when e.Metadata.FindProperty("IsDeleted") is not null
               && e.Property("IsDeleted").IsModified && (bool)e.Property("IsDeleted").CurrentValue! => "Deleted",
        _ => "Updated",
    };

    private static string? DescribeChanges(EntityEntry e)
    {
        var props = e.Properties.Where(p => !AuditExcludedProperties.Contains(p.Metadata.Name) && !p.Metadata.IsPrimaryKey());
        Dictionary<string, object?> changes = e.State switch
        {
            EntityState.Added => props.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue),
            EntityState.Deleted => props.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue),
            _ => props.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                .ToDictionary(p => p.Metadata.Name, p => (object?)new { from = p.OriginalValue, to = p.CurrentValue }),
        };
        return changes.Count == 0 ? null : JsonSerializer.Serialize(changes, AuditJsonOptions);
    }

    private sealed record PendingAudit(EntityEntry Entry, string Action, string? Changes)
    {
        public AuditLog ToAuditLog(DateTime now, ICurrentUser user) => new()
        {
            Timestamp = now,
            UserId = user.UserId,
            Username = user.Username ?? "system",
            Action = Action,
            EntityType = Entry.Metadata.ClrType.Name,
            EntityId = string.Join(",", Entry.Metadata.FindPrimaryKey()!.Properties
                .Select(p => Entry.Property(p.Name).CurrentValue?.ToString())),
            Changes = Changes,
        };
    }
}
