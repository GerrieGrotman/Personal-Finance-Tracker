using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class AccountRow
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = "";

    public string Institution { get; set; } = "";

    public string Type { get; set; } = "";

    public string MaskedNumber { get; set; } = "";

    public decimal OpeningBalance { get; set; }

    public DateOnly OpeningDate { get; set; }

    public Guid OwnerId { get; set; }
}

internal sealed class OutboxRow
{
    public Guid EventId { get; set; }

    public Guid CorrelationId { get; set; }

    public DateTimeOffset OccurredUtc { get; set; }

    public string Type { get; set; } = "";

    public string Payload { get; set; } = "";

    public byte Status { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset NextAttemptUtc { get; set; }

    public string? LastError { get; set; }

    public DateTimeOffset? ProcessedUtc { get; set; }
}

internal sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<AccountRow> Accounts => Set<AccountRow>();

    public DbSet<OutboxRow> Outbox => Set<OutboxRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sqlite = options.Extensions.Any(extension =>
            extension.GetType().Name.Contains("Sqlite", StringComparison.Ordinal));
        var schema = sqlite ? null : "ledger";

        modelBuilder.Entity<AccountRow>(entity =>
        {
            entity.ToTable("Accounts", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.DisplayName).HasMaxLength(80).IsRequired();
            entity.Property(row => row.Institution).HasMaxLength(80).IsRequired();
            entity.Property(row => row.Type).HasMaxLength(40).IsRequired();
            entity.Property(row => row.MaskedNumber).HasMaxLength(32).IsRequired();
            entity.Property(row => row.OpeningBalance).HasPrecision(18, 2);
        });

        modelBuilder.Entity<OutboxRow>(entity =>
        {
            entity.ToTable("Outbox", schema);
            entity.HasKey(row => row.EventId);
            entity.Property(row => row.Type).HasMaxLength(200).IsRequired();
            entity.Property(row => row.Payload).IsRequired();
            entity.Property(row => row.LastError).HasMaxLength(2000);
            entity.HasIndex(row => new { row.Status, row.NextAttemptUtc });
        });
    }
}
