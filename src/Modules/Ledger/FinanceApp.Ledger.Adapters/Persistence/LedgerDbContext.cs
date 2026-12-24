using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class AccountRow
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = "";

    public string Institution { get; set; } = "";

    public string Type { get; set; } = "";

    public string MaskedNumber { get; set; } = "";

    public string? Last4 { get; set; }

    public string? EncryptedNumber { get; set; }

    public decimal? OpeningBalance { get; set; }

    public DateOnly? OpeningDate { get; set; }

    public Guid OwnerId { get; set; }
}

internal sealed class CardRow
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid OwnerId { get; set; }

    public string Last4 { get; set; } = "";

    public string? EncryptedNumber { get; set; }

    public string Label { get; set; } = "";

    public bool IsActive { get; set; }
}

internal sealed class TransactionRow
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid OwnerId { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly? Time { get; set; }

    public string TimeSource { get; set; } = "";

    public string Description { get; set; } = "";

    public decimal Amount { get; set; }

    public decimal Balance { get; set; }

    public string Fingerprint { get; set; } = "";

    public Guid? CategoryId { get; set; }

    public string Channel { get; set; } = "Unknown";

    public Guid? CardId { get; set; }

    public string? CardLast4 { get; set; }

    public string Kind { get; set; } = "Other";

    public bool StaffPayment { get; set; }

    public string? WorkNote { get; set; }
}

internal sealed class StatementRow
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public int? StatementNumber { get; set; }

    public DateOnly ClosingDate { get; set; }

    public decimal? OpeningBalance { get; set; }

    public decimal ClosingBalance { get; set; }

    public string? FileId { get; set; }

    public string? FileName { get; set; }

    public string? ContentType { get; set; }

    public long? ByteSize { get; set; }

    public string? FileHash { get; set; }

    public DateTimeOffset? StoredUtc { get; set; }

    public string? Provider { get; set; }
}

internal sealed class BalanceSnapshotRow
{
    public Guid AccountId { get; set; }

    public DateOnly Date { get; set; }

    public decimal Balance { get; set; }

    public string Source { get; set; } = "Statement";
}

internal sealed class AccountShareRow
{
    public Guid AccountId { get; set; }

    public Guid GranteeUserId { get; set; }

    public int Level { get; set; }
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

internal sealed class AllocationRow
{
    public Guid Id { get; set; }
    public Guid TransactionId { get; set; }
    public Guid AccountId { get; set; }
    public decimal Amount { get; set; }
    public Guid? SlipLineId { get; set; }
    public string Source { get; set; } = "";
    public decimal? Percentage { get; set; }
    public string? Note { get; set; }
}

internal sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<AccountRow> Accounts => Set<AccountRow>();

    public DbSet<OutboxRow> Outbox => Set<OutboxRow>();

    public DbSet<CardRow> Cards => Set<CardRow>();

    public DbSet<TransactionRow> Transactions => Set<TransactionRow>();

    public DbSet<AccountShareRow> AccountShares => Set<AccountShareRow>();

    public DbSet<BalanceSnapshotRow> BalanceSnapshots => Set<BalanceSnapshotRow>();

    public DbSet<StatementRow> Statements => Set<StatementRow>();

    public DbSet<AllocationRow> Allocations => Set<AllocationRow>();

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

        modelBuilder.Entity<CardRow>(entity =>
        {
            entity.ToTable("Cards", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Last4).HasMaxLength(4).IsRequired();
            entity.Property(row => row.Label).HasMaxLength(40).IsRequired();
        });

        modelBuilder.Entity<TransactionRow>(entity =>
        {
            entity.ToTable("Transactions", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Description).HasMaxLength(200).IsRequired();
            entity.Property(row => row.TimeSource).HasMaxLength(20).IsRequired();
            entity.Property(row => row.Fingerprint).HasMaxLength(64).IsRequired();
            entity.Property(row => row.Amount).HasPrecision(18, 2);
            entity.Property(row => row.Balance).HasPrecision(18, 2);
            entity.Property(row => row.Channel).HasMaxLength(20).IsRequired();
            entity.Property(row => row.Kind).HasMaxLength(32).IsRequired();
            entity.Property(row => row.CardLast4).HasMaxLength(4);
            entity.Property(row => row.WorkNote).HasMaxLength(200);
            entity.HasIndex(row => new { row.AccountId, row.Fingerprint }).IsUnique();
        });

        modelBuilder.Entity<StatementRow>(entity =>
        {
            entity.ToTable("Statements", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.OpeningBalance).HasPrecision(18, 2);
            entity.Property(row => row.ClosingBalance).HasPrecision(18, 2);
            entity.Property(row => row.FileId).HasMaxLength(200);
            entity.Property(row => row.FileName).HasMaxLength(200);
            entity.Property(row => row.ContentType).HasMaxLength(100);
            entity.Property(row => row.FileHash).HasMaxLength(64);
            entity.Property(row => row.Provider).HasMaxLength(40);
            entity.HasIndex(row => new { row.AccountId, row.ClosingDate });
            entity.HasIndex(row => row.FileHash);
        });

        modelBuilder.Entity<BalanceSnapshotRow>(entity =>
        {
            entity.ToTable("BalanceSnapshots", schema);
            entity.HasKey(row => new { row.AccountId, row.Date });
            entity.Property(row => row.Balance).HasPrecision(18, 2);
            entity.Property(row => row.Source).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<AllocationRow>(entity =>
        {
            entity.ToTable("Allocations", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Amount).HasPrecision(18, 2);
            entity.Property(row => row.Percentage).HasPrecision(5, 2);
            entity.Property(row => row.Note).HasMaxLength(200);
            entity.Property(row => row.Source).HasMaxLength(20).IsRequired();
            entity.HasIndex(row => row.TransactionId);
        });

        modelBuilder.Entity<AccountShareRow>(entity =>
        {
            entity.ToTable("AccountShares", schema);
            entity.HasKey(row => new { row.AccountId, row.GranteeUserId });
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
