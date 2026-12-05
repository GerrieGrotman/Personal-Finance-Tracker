using System.Reflection;
using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace FinanceApp.ArchitectureTests;

internal sealed record Rule(string Id, string Title, string Why, string Fix, string Read)
{
    public string Format(string subject, IEnumerable<string>? offenders) => $"""

        [{Id}] {Title} violated in {subject}
          Offenders: {(offenders is null ? "(see subject)" : string.Join(", ", offenders))}
          Why:  {Why}
          Fix:  {Fix}
          Read: {Read}
        """;
}

internal static class Rules
{
    public static readonly Rule AT01 = new(
        "AT-01",
        "Dependency Rule",
        "Dependencies point inward only. Use cases and the domain must not know about UI, database or external services; that is what lets an agent change one slice without loading adapters, and lets tests run without infrastructure.",
        "Remove the reference from Domain/Application. Declare a port (interface) in Application/Ports named for what the use case needs, implement it in Adapters, register it in <Module>Module.",
        "ARCHITECTURE.md 1.1 and 3.1, ADR-0001");

    public static readonly Rule AT02 = new(
        "AT-02",
        "Module isolation",
        "A module's internals can change freely only if nobody else depends on them. Other modules may see Contracts only; this keeps the context an agent needs per change small.",
        "Use the other module's Contracts (public API or integration event). Need something new? Add it to that module's Contracts in its own change with a spec update.",
        "ARCHITECTURE.md 2 and 13.3, ADR-0002");

    public static readonly Rule AT03 = new(
        "AT-03",
        "Slice independence",
        "A slice is the unit of change. If slices reference each other, changing one forces reading and re-testing the others.",
        "Move the shared behaviour into Domain (rule), Application/Ports (capability) or BuildingBlocks. A five-line duplicate is better than a shared dependency.",
        "ARCHITECTURE.md 4.2 (R-42)");

    public static readonly Rule AT06 = new(
        "AT-06",
        "Scoped queries",
        "Category and account permissions must hold in the data layer, or a user can see Income, or someone else's private account, through a new query, export or total.",
        "Implement IScopedQueryHandler<,> and call scope.ApplyTo(...) with category and account constraints (R-61a). If the query is truly global, use [Unscoped(\"reason\")] and add the handler to spec/security/unscoped-queries.txt (Owner reviews).",
        "ARCHITECTURE.md 7.1 (R-60..R-64, R-61a), ADR-0011, ADR-0014");

    public static readonly Rule AT11 = new(
        "AT-11",
        "No cross-schema SQL",
        "Schema per module is the data-level module boundary. Cross-schema joins make modules impossible to change or extract independently.",
        "Read through the other module's public query API, or keep a local snapshot fed by its integration events.",
        "ARCHITECTURE.md 6 (R-71), ADR-0007");

    public static readonly Rule AT14 = new(
        "AT-14",
        "Slice shape",
        "Every use case has the same files, so an agent can find, copy and review any slice without learning a new layout.",
        "Run `dotnet new finance-slice --module <M> --name <UseCase> --kind command|query|event` to scaffold the missing files, or rename to match R-41.",
        "ARCHITECTURE.md 4.2 (R-41, R-46) and 16.3, ADR-0003");

    public static readonly Rule AT15 = new(
        "AT-15",
        "Aggregate per command",
        "Uniformity: every write goes through a domain aggregate, even a trivial one, so business rules always have one home and every command handler reads the same way.",
        "Load the aggregate through its repository port, change state with an aggregate method, and save it. Create a thin aggregate if there is none. Do not write to tables from the handler.",
        "ARCHITECTURE.md 5 (R-50), ADR-0003");

    public static readonly Rule AT16 = new(
        "AT-16",
        "Module docs and golden examples",
        "The module README and AGENTS.md are what an agent reads instead of the whole module. If they drift from the code, they mislead.",
        "Update src/Modules/<M>/README.md (headings Purpose, Public contracts, Invariants, Events in, Events out) so it lists the events the code publishes and consumes. Golden examples must exist and be listed in spec/golden-examples.md.",
        "ARCHITECTURE.md 16.1 and 16.2 (R-100..R-102)");

    public static readonly Rule AT17 = new(
        "AT-17",
        "Outbox discipline",
        "Integration events must be enqueued in the same transaction as the state change, or a crash loses them or announces changes that were rolled back.",
        "Call IIntegrationEventOutbox.Enqueue from the event mapper. Never use IEventDispatcher, OutboxDispatcher or the bus from module code.",
        "ARCHITECTURE.md 5.1 (R-57), ADR-0004");

    public static readonly Rule AT18 = new(
        "AT-18",
        "No frequent timers",
        "Azure SQL free tier auto-pauses after 15 idle minutes. A poller or frequent timer keeps it awake and burns the free vCore-seconds.",
        "Drain on request, or use the daily trigger and the manual drain endpoint (R-59). If you truly need a frequent job, write an ADR first.",
        "ARCHITECTURE.md 5.1 (R-59), ADR-0004");

    public static readonly Rule AT19 = new(
        "AT-19",
        "Account scope",
        "Accounts are private to their owners by default. A report, export or net-balance total that skips account access would leak one person's finances to another.",
        "Call scope.ApplyTo(..., accountColumn: ...) (or the account-access overload) in the query. Totals-only shares must not be used in a transaction drill-down. If the query has no account dimension, list the handler file name in spec/security/unscoped-accounts.txt with a reason.",
        "ARCHITECTURE.md 7.1 (R-61a), ADR-0014");

    public static readonly IReadOnlyList<Rule> Tier1 = [AT01, AT02, AT03, AT06, AT11, AT14, AT15, AT16, AT17, AT18, AT19];
}

internal static class Repo
{
    public static string Root { get; } = FindRoot();

    public static string Path(string relative) =>
        System.IO.Path.GetFullPath(System.IO.Path.Combine(Root, relative.Replace('/', System.IO.Path.DirectorySeparatorChar)));

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(System.IO.Path.Combine(dir.FullName, "FinanceApp.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Could not find FinanceApp.sln above the test output.");
    }
}

internal static class Arch
{
    public static readonly string[] Modules =
        ["Ledger", "Categorisation", "Identity", "Reporting", "Documents"];

    public static IEnumerable<object[]> ModuleData() => Modules.Select(module => new object[] { module });

    public static Assembly Load(string module, string layer) => Assembly.Load($"FinanceApp.{module}.{layer}");

    public static string[] ReferencedNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name!).ToArray();

    public static void Check(Rule rule, bool ok, string subject, IEnumerable<string>? offenders = null)
    {
        if (!ok)
        {
            Assert.Fail(rule.Format(subject, offenders));
        }
    }

    public static void Check(Rule rule, TestResult result, string subject) =>
        Check(rule, result.IsSuccessful, subject, result.FailingTypeNames);

    public static readonly string[] OuterRing =
    [
        "Microsoft.EntityFrameworkCore",
        "Dapper",
        "Microsoft.Data.SqlClient",
        "System.Data",
        "System.Data.Common",
        "Microsoft.AspNetCore",
        "Microsoft.Azure.Functions",
        "Azure.",
        "Google.",
        "Microsoft.Identity",
        "System.Net.Http",
        "ClosedXML"
    ];

    // No trailing word boundary: ListAccounts and accountColumn must count (section 0.4).
    public static readonly Regex Accountish = new(
        "(Account|Transaction|Balance|NetBalance|SpendingByCard|InterestByAccount)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static readonly Regex ApplyAccount = new(
        @"ApplyTo\s*\([^;]*account",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public static IEnumerable<string> AllowList(string relative)
    {
        var path = Repo.Path(relative);
        if (!File.Exists(path))
        {
            return [];
        }

        return File.ReadAllLines(path)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split('\t')[0].Trim());
    }
}
