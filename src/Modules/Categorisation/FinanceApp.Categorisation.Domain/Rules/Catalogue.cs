using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Categorisation.Domain.Rules;

internal readonly record struct RuleId(Guid Value);
internal readonly record struct AreaId(Guid Value);

internal static class CatalogueErrors
{
    public static readonly Error NameRequired = new("Categorisation.NameRequired", "A name is required.");
    public static readonly Error TokenRequired = new("Categorisation.Rule.TokenRequired", "A rule needs a token.");
    public static readonly Error NotPending = new("Categorisation.Rule.NotPending", "Only a learned or suggested rule can be approved.");
    public static readonly Error BucketUnknown = new("Categorisation.BucketUnknown", "Bucket is farm, tax, employee-ra, capital-gain, or blank.");
}

internal enum RuleSource
{
    Rule = 1,
    Me = 2,
    Manual = 3,
    Learned = 4,
    AiSuggested = 5
}

internal sealed class Category : AggregateRoot<CategoryId>
{
    private Category(CategoryId id, string name, string bucket) : base(id)
    {
        Name = name;
        Bucket = bucket;
    }

    public string Name { get; }

    public string Bucket { get; }

    public static Result<Category> Create(CategoryId id, string name, string? bucket = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CatalogueErrors.NameRequired;
        }

        var normalised = (bucket ?? "").Trim().ToLowerInvariant();
        if (normalised is not ("" or "farm" or "tax" or "employee-ra" or "capital-gain"))
        {
            return CatalogueErrors.BucketUnknown;
        }

        return new Category(id, name.Trim(), normalised);
    }
}

internal sealed class Area : AggregateRoot<AreaId>
{
    private Area(AreaId id, string name) : base(id) => Name = name;

    public string Name { get; }

    public static Result<Area> Create(AreaId id, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CatalogueErrors.NameRequired;
        }

        return new Area(id, name.Trim());
    }
}

internal sealed class MappingRule : AggregateRoot<RuleId>
{
    private MappingRule(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source, int version) : base(id)
    {
        Token = token;
        CategoryId = categoryId;
        Priority = priority;
        Source = source;
        Version = version;
    }

    public string Token { get; }

    public CategoryId CategoryId { get; }

    public int Priority { get; }

    public RuleSource Source { get; private set; }

    public int Version { get; }

    public bool Superseded { get; private set; }

    public bool AutoApplies => !Superseded && Source is RuleSource.Rule or RuleSource.Me;

    public static Result<MappingRule> Propose(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return CatalogueErrors.TokenRequired;
        }

        return new MappingRule(id, token.Trim(), categoryId, priority, source, 1);
    }

    public bool Matches(string description) =>
        description.Contains(Token, StringComparison.OrdinalIgnoreCase);

    public Result<MappingRule> ApproveAsNewVersion(RuleId newId)
    {
        if (Superseded || Source is not (RuleSource.Learned or RuleSource.AiSuggested))
        {
            return CatalogueErrors.NotPending;
        }

        Superseded = true;
        return new MappingRule(newId, Token, CategoryId, Priority, RuleSource.Rule, Version + 1);
    }

    public Result<bool> Reject()
    {
        if (Superseded || Source is not (RuleSource.Learned or RuleSource.AiSuggested))
        {
            return CatalogueErrors.NotPending;
        }

        Superseded = true;
        return true;
    }

    internal static MappingRule Restore(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source, int version, bool superseded)
    {
        var rule = new MappingRule(id, token, categoryId, priority, source, version);
        rule.Superseded = superseded;
        return rule;
    }
}

internal static class RuleBook
{
    public static MappingRule? Best(string description, IEnumerable<MappingRule> rules) =>
        rules.Where(rule => rule.AutoApplies && rule.Matches(description))
            .OrderByDescending(rule => rule.Priority)
            .FirstOrDefault();
}
