using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Identity.Domain.Access;

internal readonly record struct EntryId(Guid Value);

internal static class AccessErrors
{
    public static readonly Error SubjectRequired = new("Identity.SubjectRequired", "An allow-list entry needs a subject.");
    public static readonly Error RoleUnknown = new("Identity.RoleUnknown", "Role is Owner or Member.");
    public static readonly Error NotAllowed = new("Identity.NotAllowed", "That sign-in is not on the allow-list.");
    public static readonly Error NotOwner = new("Identity.NotOwner", "Only the owner can drain the outbox.");
}

internal sealed class AllowListEntry : AggregateRoot<EntryId>
{
    private readonly List<Guid> _categories = [];

    private AllowListEntry(EntryId id, string subject, string role) : base(id)
    {
        Subject = subject;
        Role = role;
    }

    public string Subject { get; }

    public string Role { get; }

    public bool IsActive { get; private set; } = true;

    public IReadOnlyList<Guid> Categories => _categories;

    public static Result<AllowListEntry> Add(EntryId id, string subject, string role)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Contains('@'))
        {
            return AccessErrors.SubjectRequired;
        }

        var normalised = role.Trim().ToLowerInvariant();
        if (normalised is not ("owner" or "member"))
        {
            return AccessErrors.RoleUnknown;
        }

        return new AllowListEntry(id, subject.Trim(), normalised == "owner" ? "Owner" : "Member");
    }

    public Result<bool> Grant(Guid categoryId)
    {
        if (!_categories.Contains(categoryId))
        {
            _categories.Add(categoryId);
        }

        return true;
    }

    internal static AllowListEntry Restore(EntryId id, string subject, string role, IEnumerable<Guid> categories)
    {
        var entry = new AllowListEntry(id, subject, role);
        entry._categories.AddRange(categories);
        return entry;
    }
}
