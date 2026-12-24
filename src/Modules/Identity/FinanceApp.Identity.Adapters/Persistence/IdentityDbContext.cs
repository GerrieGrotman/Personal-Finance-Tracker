using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Identity.Adapters.Persistence;

internal sealed class EntryRow
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = "";
    public string Role { get; set; } = "";
    public List<CategoryGrantRow> Grants { get; set; } = [];
}

internal sealed class CategoryGrantRow
{
    public Guid EntryId { get; set; }
    public Guid CategoryId { get; set; }
}

internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<EntryRow> Entries => Set<EntryRow>();
    public DbSet<CategoryGrantRow> Grants => Set<CategoryGrantRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var sqlite = options.Extensions.Any(extension => extension.GetType().Name.Contains("Sqlite", StringComparison.Ordinal));
        var schema = sqlite ? null : "identity";
        modelBuilder.Entity<EntryRow>(entity =>
        {
            entity.ToTable("AllowList", schema);
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Subject).HasMaxLength(120);
            entity.HasIndex(row => row.Subject).IsUnique();
            entity.HasMany(row => row.Grants).WithOne().HasForeignKey(row => row.EntryId);
        });
        modelBuilder.Entity<CategoryGrantRow>(entity =>
        {
            entity.ToTable("CategoryGrants", schema);
            entity.HasKey(row => new { row.EntryId, row.CategoryId });
        });
    }
}

internal sealed class SqlAllowList(IdentityDbContext db) : IAllowList
{
    public Task AddAsync(AllowListEntry entry, CancellationToken cancellationToken)
    {
        db.Entries.Add(new EntryRow { Id = entry.Id.Value, Subject = entry.Subject, Role = entry.Role });
        return Task.CompletedTask;
    }

    public async Task<AllowListEntry?> FindBySubjectAsync(string subject, CancellationToken cancellationToken)
    {
        var row = await db.Entries.Include(entry => entry.Grants).FirstOrDefaultAsync(entry => entry.Subject == subject, cancellationToken);
        return row is null
            ? null
            : AllowListEntry.Restore(new EntryId(row.Id), row.Subject, row.Role, row.Grants.Select(grant => grant.CategoryId));
    }

    public Task<AllowListEntry?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        FindRowAsync(entry => entry.Id == userId, cancellationToken);

    public Task<AllowListEntry?> FindOwnerAsync(CancellationToken cancellationToken) =>
        FindRowAsync(entry => entry.Role == "Owner", cancellationToken);

    private async Task<AllowListEntry?> FindRowAsync(System.Linq.Expressions.Expression<Func<EntryRow, bool>> predicate, CancellationToken cancellationToken)
    {
        var row = await db.Entries.Include(entry => entry.Grants).FirstOrDefaultAsync(predicate, cancellationToken);
        return row is null
            ? null
            : AllowListEntry.Restore(new EntryId(row.Id), row.Subject, row.Role, row.Grants.Select(grant => grant.CategoryId));
    }

    public async Task SaveAsync(AllowListEntry entry, CancellationToken cancellationToken)
    {
        var row = await db.Entries.Include(item => item.Grants).FirstAsync(item => item.Id == entry.Id.Value, cancellationToken);
        var wanted = entry.Categories.ToHashSet();
        row.Grants.RemoveAll(grant => !wanted.Contains(grant.CategoryId));
        foreach (var categoryId in wanted.Where(id => row.Grants.All(grant => grant.CategoryId != id)))
        {
            row.Grants.Add(new CategoryGrantRow { EntryId = row.Id, CategoryId = categoryId });
        }
    }

    public Task CommitAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
