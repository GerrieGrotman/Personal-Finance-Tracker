using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Documents.Adapters.Persistence;

internal sealed class SlipRow
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string FileId { get; set; } = "";
    public string Supplier { get; set; } = "";
    public DateOnly CapturedOn { get; set; }
    public string Kind { get; set; } = "slip";
    public bool Cash { get; set; }
    public decimal Total { get; set; }
    public decimal Vat { get; set; }
    public decimal Discount { get; set; }
    public Guid? MatchedTransactionId { get; set; }
    public string? CardLast4 { get; set; }
    public string? FileHash { get; set; }
    public string? ContentKey { get; set; }
    public string? ExternalLink { get; set; }
    public string? ExternalPath { get; set; }
    public string? Notes { get; set; }
    public string? Bucket { get; set; }
    public List<SlipLineRow> Lines { get; set; } = [];
    public List<SlipPageRow> Pages { get; set; } = [];
}

internal sealed class SlipPageRow
{
    public Guid Id { get; set; }
    public Guid SlipId { get; set; }
    public int PageNumber { get; set; }
    public string Role { get; set; } = "purchase";
    public string? FileHash { get; set; }
}

internal sealed class SlipLineRow
{
    public Guid Id { get; set; }
    public Guid SlipId { get; set; }
    public string LineText { get; set; } = "";
    public decimal Amount { get; set; }
    public Guid? AccountId { get; set; }
    public bool Remainder { get; set; }
}

internal sealed class DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : DbContext(options)
{
    public DbSet<SlipRow> Slips => Set<SlipRow>();
    public DbSet<SlipLineRow> SlipLines => Set<SlipLineRow>();
    public DbSet<SlipPageRow> SlipPages => Set<SlipPageRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sqlite = options.Extensions.Any(extension => extension.GetType().Name.Contains("Sqlite", StringComparison.Ordinal));
        var schema = sqlite ? null : "documents";
        modelBuilder.Entity<SlipRow>(entity =>
        {
            entity.ToTable("Slips", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.FileId).HasMaxLength(200);
            entity.Property(row => row.Supplier).HasMaxLength(80);
            entity.Property(row => row.Kind).HasMaxLength(20);
            entity.Property(row => row.CardLast4).HasMaxLength(4);
            entity.Property(row => row.FileHash).HasMaxLength(64);
            entity.Property(row => row.ContentKey).HasMaxLength(200);
            entity.Property(row => row.ExternalLink).HasMaxLength(2000);
            entity.Property(row => row.ExternalPath).HasMaxLength(2000);
            entity.Property(row => row.Notes).HasMaxLength(2000);
            entity.Property(row => row.Bucket).HasMaxLength(40);
            entity.Property(row => row.Total).HasPrecision(18, 2);
            entity.Property(row => row.Vat).HasPrecision(18, 2);
            entity.Property(row => row.Discount).HasPrecision(18, 2);
            entity.HasMany(row => row.Lines).WithOne().HasForeignKey(line => line.SlipId);
            entity.HasMany(row => row.Pages).WithOne().HasForeignKey(page => page.SlipId);
        });
        modelBuilder.Entity<SlipPageRow>(entity =>
        {
            entity.ToTable("SlipPages", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Role).HasMaxLength(20);
            entity.Property(row => row.FileHash).HasMaxLength(64);
        });
        modelBuilder.Entity<SlipLineRow>(entity =>
        {
            entity.ToTable("SlipLines", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.LineText).HasMaxLength(200);
            entity.Property(row => row.Amount).HasPrecision(18, 2);
        });
    }
}
