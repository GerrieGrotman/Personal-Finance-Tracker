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
    public static readonly Error GroupUnknown = new("Categorisation.GroupUnknown", "That accounting group is not on the chart.");
    public static readonly Error MatchModeUnknown = new("Categorisation.Rule.MatchModeUnknown", "matchMode is contains, prefix, exact, or regex.");
}

internal static class ChartOfAccounts
{
    public const string Household = "Household";
    public const string FarmRunning = "Farm running costs";
    public const string FarmEquipment = "Farm equipment";
    public const string FarmImprovements = "Farm property improvements";
    public const string HomeImprovements = "Home improvements";
    public const string Income = "Income";
    public const string Tax = "Tax";
    public const string Retirement = "Employee retirement";
    public const string Transfers = "Transfers and savings";
    public const string Unallocated = "Unallocated";

    public static readonly Guid UnallocatedId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    public static readonly string[] Groups =
    [
        Household, FarmRunning, FarmEquipment, FarmImprovements, HomeImprovements,
        Income, Tax, Retirement, Transfers, Unallocated
    ];

    public static string GroupFromBucket(string bucket) => bucket switch
    {
        "farm" => FarmRunning,
        "tax" => Tax,
        "employee-ra" => Retirement,
        "capital-gain" => FarmImprovements,
        _ => Household
    };

    public static string BucketFromGroup(string group) => group switch
    {
        FarmRunning or FarmEquipment => "farm",
        FarmImprovements or HomeImprovements => "capital-gain",
        Tax => "tax",
        Retirement => "employee-ra",
        _ => ""
    };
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
    private Category(CategoryId id, string name, string bucket, string group) : base(id)
    {
        Name = name;
        Bucket = bucket;
        Group = group;
        AccountType = group is ChartOfAccounts.Income ? "income" : group is ChartOfAccounts.Transfers or ChartOfAccounts.Retirement ? "transfer" : "expense";
        Farm = group is ChartOfAccounts.FarmRunning or ChartOfAccounts.FarmEquipment or ChartOfAccounts.FarmImprovements;
        CapitalGains = group is ChartOfAccounts.FarmImprovements or ChartOfAccounts.HomeImprovements;
        Tax = group is ChartOfAccounts.Tax;
        CountsInSpending = group is not (ChartOfAccounts.FarmImprovements or ChartOfAccounts.HomeImprovements or ChartOfAccounts.Tax or ChartOfAccounts.Retirement or ChartOfAccounts.Transfers or ChartOfAccounts.Income);
    }

    public string Name { get; }

    public string Bucket { get; }

    public string Group { get; }

    public string AccountType { get; }

    public bool CountsInSpending { get; }

    public bool Farm { get; }

    public bool CapitalGains { get; }

    public bool Tax { get; }

    public static Result<Category> Create(CategoryId id, string name, string? bucket = null, string? group = null)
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

        var chosen = string.IsNullOrWhiteSpace(group) ? ChartOfAccounts.GroupFromBucket(normalised) : group.Trim();
        if (!ChartOfAccounts.Groups.Contains(chosen, StringComparer.Ordinal))
        {
            return CatalogueErrors.GroupUnknown;
        }

        if (string.IsNullOrWhiteSpace(bucket))
        {
            normalised = ChartOfAccounts.BucketFromGroup(chosen);
        }

        return new Category(id, name.Trim(), normalised, chosen);
    }
}

internal sealed class MixedSupplier
{
    private MixedSupplier(string token) => Token = token;

    public string Token { get; }

    public static Result<MixedSupplier> Mark(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return CatalogueErrors.TokenRequired;
        }

        return new MixedSupplier(token.Trim());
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
    private MappingRule(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source, int version, RuleLevel level, RuleMatchMode matchMode) : base(id)
    {
        Token = token;
        CategoryId = categoryId;
        Priority = priority;
        Source = source;
        Version = version;
        Level = level;
        MatchMode = matchMode;
    }

    public string Token { get; }

    public CategoryId CategoryId { get; }

    public int Priority { get; }

    public RuleSource Source { get; private set; }

    public int Version { get; }

    public RuleLevel Level { get; }

    public RuleMatchMode MatchMode { get; }

    public bool Superseded { get; private set; }

    public bool AutoApplies => !Superseded && Source is RuleSource.Rule or RuleSource.Me;

    public static Result<MappingRule> Propose(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source, RuleLevel level = RuleLevel.Supplier, RuleMatchMode matchMode = RuleMatchMode.Contains)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return CatalogueErrors.TokenRequired;
        }

        if (matchMode == RuleMatchMode.Regex)
        {
            try
            {
                _ = new System.Text.RegularExpressions.Regex(token.Trim(), System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException)
            {
                return CatalogueErrors.MatchModeUnknown;
            }
        }

        return new MappingRule(id, token.Trim(), categoryId, priority, source, 1, level, matchMode);
    }

    public bool Matches(string description)
    {
        return MatchMode switch
        {
            RuleMatchMode.Prefix => description.StartsWith(Token, StringComparison.OrdinalIgnoreCase),
            RuleMatchMode.Exact => string.Equals(description.Trim(), Token, StringComparison.OrdinalIgnoreCase),
            RuleMatchMode.Regex => MatchesRegex(description),
            _ => description.Contains(Token, StringComparison.OrdinalIgnoreCase)
        };
    }

    private bool MatchesRegex(string description)
    {
        try
        {
            return System.Text.RegularExpressions.Regex.IsMatch(
                description,
                Token,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant,
                TimeSpan.FromMilliseconds(100));
        }
        catch (System.Text.RegularExpressions.RegexMatchTimeoutException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public Result<MappingRule> ApproveAsNewVersion(RuleId newId)
    {
        if (Superseded || Source is not (RuleSource.Learned or RuleSource.AiSuggested))
        {
            return CatalogueErrors.NotPending;
        }

        Superseded = true;
        return new MappingRule(newId, Token, CategoryId, Priority, RuleSource.Rule, Version + 1, Level, MatchMode);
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

    internal static MappingRule Restore(RuleId id, string token, CategoryId categoryId, int priority, RuleSource source, int version, bool superseded, RuleLevel level = RuleLevel.Supplier, RuleMatchMode matchMode = RuleMatchMode.Contains)
    {
        var rule = new MappingRule(id, token, categoryId, priority, source, version, level, matchMode);
        rule.Superseded = superseded;
        return rule;
    }
}

internal enum RuleLevel
{
    Supplier = 1,
    Item = 2
}

internal enum RuleMatchMode
{
    Contains = 1,
    Prefix = 2,
    Exact = 3,
    Regex = 4
}

internal static class RuleMatchModes
{
    public static RuleMatchMode Parse(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "prefix" => RuleMatchMode.Prefix,
        "exact" => RuleMatchMode.Exact,
        "regex" => RuleMatchMode.Regex,
        _ => RuleMatchMode.Contains
    };

    public static string Name(RuleMatchMode mode) => mode switch
    {
        RuleMatchMode.Prefix => "prefix",
        RuleMatchMode.Exact => "exact",
        RuleMatchMode.Regex => "regex",
        _ => "contains"
    };
}

internal sealed record MatchDecision(MappingRule? Rule, string Reason);

internal static class RuleBook
{
    public static MappingRule? Best(string description, IEnumerable<MappingRule> rules) =>
        Decide(description, rules, [], []).Rule;

    public static MatchDecision Decide(
        string description,
        IEnumerable<MappingRule> rules,
        IReadOnlyCollection<string> mixedSuppliers,
        IReadOnlyList<(string Token, Guid AccountId)> pastChoices)
    {
        var auto = rules.Where(rule => rule.AutoApplies && rule.Matches(description)).ToArray();
        var items = auto.Where(rule => rule.Level == RuleLevel.Item).ToArray();
        if (items.Length > 0)
        {
            return Pick(items, "item");
        }

        var itemToken = pastChoices.Select(choice => choice.Token).FirstOrDefault(token => description.Contains(token, StringComparison.OrdinalIgnoreCase));
        if (itemToken is not null)
        {
            var accounts = pastChoices.Where(choice => string.Equals(choice.Token, itemToken, StringComparison.OrdinalIgnoreCase)).Select(choice => choice.AccountId).Distinct().ToArray();
            if (accounts.Length > 1)
            {
                return new MatchDecision(null, "history");
            }
        }

        if (mixedSuppliers.Any(token => description.Contains(token, StringComparison.OrdinalIgnoreCase)))
        {
            return new MatchDecision(null, "mixed");
        }

        var suppliers = auto.Where(rule => rule.Level == RuleLevel.Supplier).ToArray();
        return suppliers.Length == 0 ? new MatchDecision(null, "none") : Pick(suppliers, "supplier");
    }

    private static MatchDecision Pick(MappingRule[] matches, string reason)
    {
        var top = matches.Max(rule => rule.Priority);
        var winners = matches.Where(rule => rule.Priority == top).ToArray();
        if (winners.Select(rule => rule.CategoryId.Value).Distinct().Count() > 1)
        {
            return new MatchDecision(null, "conflict");
        }

        return new MatchDecision(winners[0], reason);
    }
}
