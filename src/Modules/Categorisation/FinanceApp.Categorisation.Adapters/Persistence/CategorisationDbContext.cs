using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Categorisation.Adapters.Persistence;

internal sealed class CategoryRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Bucket { get; set; } = "";
    public string AccountGroup { get; set; } = "Household";
    public string AccountType { get; set; } = "expense";
    public bool CountsInSpending { get; set; } = true;
    public bool Farm { get; set; }
    public bool CapitalGains { get; set; }
    public bool Tax { get; set; }
}

internal sealed class AreaRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
}

internal sealed class RuleRow
{
    public Guid Id { get; set; }
    public string Token { get; set; } = "";
    public Guid CategoryId { get; set; }
    public int Priority { get; set; }
    public int Source { get; set; }
    public int Version { get; set; } = 1;
    public bool Superseded { get; set; }
    public int Level { get; set; } = 1;
    public string MatchMode { get; set; } = "contains";
}

internal sealed class MixedSupplierRow
{
    public string Token { get; set; } = "";
}

internal sealed class AllocationChoiceRow
{
    public Guid Id { get; set; }
    public string Token { get; set; } = "";
    public Guid AccountId { get; set; }
    public Guid TransactionId { get; set; }
}

internal sealed class ClassificationRow
{
    public Guid TransactionId { get; set; }
    public Guid CategoryId { get; set; }
    public int Source { get; set; }
}

internal sealed class InboxRow
{
    public Guid EventId { get; set; }
    public string Handler { get; set; } = "";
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
    public string? LastError { get; set; }
}

internal sealed class CategorisationDbContext(DbContextOptions<CategorisationDbContext> options) : DbContext(options)
{
    public DbSet<CategoryRow> Categories => Set<CategoryRow>();
    public DbSet<AreaRow> Areas => Set<AreaRow>();
    public DbSet<RuleRow> Rules => Set<RuleRow>();
    public DbSet<ClassificationRow> Classifications => Set<ClassificationRow>();
    public DbSet<InboxRow> Inbox => Set<InboxRow>();

    public DbSet<OutboxRow> Outbox => Set<OutboxRow>();
    public DbSet<MixedSupplierRow> MixedSuppliers => Set<MixedSupplierRow>();
    public DbSet<AllocationChoiceRow> AllocationChoices => Set<AllocationChoiceRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sqlite = options.Extensions.Any(extension => extension.GetType().Name.Contains("Sqlite", StringComparison.Ordinal));
        var schema = sqlite ? null : "categorisation";
        modelBuilder.Entity<CategoryRow>(entity =>
        {
            entity.ToTable("Categories", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Name).HasMaxLength(80);
            entity.Property(row => row.AccountGroup).HasMaxLength(40);
            entity.Property(row => row.AccountType).HasMaxLength(20);
        });
        modelBuilder.Entity<MixedSupplierRow>(entity => { entity.ToTable("MixedSuppliers", schema); entity.HasKey(row => row.Token); entity.Property(row => row.Token).HasMaxLength(80); });
        modelBuilder.Entity<AllocationChoiceRow>(entity => { entity.ToTable("AllocationChoices", schema); entity.HasKey(row => row.Id); entity.Property(row => row.Token).HasMaxLength(80); });
        modelBuilder.Entity<AreaRow>(entity => { entity.ToTable("Areas", schema); entity.HasKey(row => row.Id); entity.Property(row => row.Name).HasMaxLength(80); });
        modelBuilder.Entity<RuleRow>(entity => { entity.ToTable("Rules", schema); entity.HasKey(row => row.Id); entity.Property(row => row.Token).HasMaxLength(80); entity.Property(row => row.MatchMode).HasMaxLength(20); });
        modelBuilder.Entity<ClassificationRow>(entity => { entity.ToTable("Classifications", schema); entity.HasKey(row => row.TransactionId); });
        modelBuilder.Entity<InboxRow>(entity => { entity.ToTable("Inbox", schema); entity.HasKey(row => new { row.EventId, row.Handler }); entity.Property(row => row.Handler).HasMaxLength(200); });
        modelBuilder.Entity<OutboxRow>(entity => { entity.ToTable("Outbox", schema); entity.HasKey(row => row.EventId); entity.Property(row => row.Type).HasMaxLength(200); entity.Property(row => row.Payload).IsRequired(); });
    }
}
