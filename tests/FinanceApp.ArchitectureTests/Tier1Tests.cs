using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FinanceApp.BuildingBlocks.Application;
using NetArchTest.Rules;

namespace FinanceApp.ArchitectureTests;

public class AT01_DependencyRuleTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Domain_depends_on_nothing_but_the_BCL_and_BuildingBlocksDomain(string module)
    {
        var refs = Arch.ReferencedNames(Arch.Load(module, "Domain"));
        var illegal = refs.Where(name =>
                !(name.StartsWith("System", StringComparison.Ordinal)
                  || name is "netstandard" or "mscorlib" or "FinanceApp.BuildingBlocks.Domain"))
            .Concat(refs.Where(name => name.StartsWith("System.Data", StringComparison.Ordinal) || name.StartsWith("System.Net", StringComparison.Ordinal)))
            .Distinct()
            .ToList();
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Domain references", illegal);

        var result = Types.InAssembly(Arch.Load(module, "Domain")).ShouldNot()
            .HaveDependencyOnAny(Arch.OuterRing
                .Append($"FinanceApp.{module}.Application")
                .Append($"FinanceApp.{module}.Adapters")
                .ToArray())
            .GetResult();
        Arch.Check(Rules.AT01, result, $"{module}.Domain types");
    }

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Application_never_depends_on_Adapters_or_outer_ring_technology(string module)
    {
        var application = Arch.Load(module, "Application");
        var result = Types.InAssembly(application).ShouldNot()
            .HaveDependencyOnAny(Arch.OuterRing
                .Append($"FinanceApp.{module}.Adapters")
                .Append("FinanceApp.BuildingBlocks.Infrastructure")
                .ToArray())
            .GetResult();
        Arch.Check(Rules.AT01, result, $"{module}.Application types");

        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "FluentValidation",
            "Microsoft.Extensions.Logging.Abstractions",
            "FinanceApp.BuildingBlocks.Domain",
            "FinanceApp.BuildingBlocks.Application",
            "FinanceApp.BuildingBlocks.Contracts",
            $"FinanceApp.{module}.Domain",
            $"FinanceApp.{module}.Contracts"
        };
        var illegal = Arch.ReferencedNames(application).Where(name =>
                !name.StartsWith("System", StringComparison.Ordinal)
                && name is not ("netstandard" or "mscorlib")
                && !allowed.Contains(name)
                && !(name.StartsWith("FinanceApp.", StringComparison.Ordinal) && name.EndsWith(".Contracts", StringComparison.Ordinal)))
            .ToList();
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Application references", illegal);
    }

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Contracts_depend_on_nothing(string module)
    {
        var illegal = Arch.ReferencedNames(Arch.Load(module, "Contracts")).Where(name =>
                !name.StartsWith("System", StringComparison.Ordinal)
                && name is not ("netstandard" or "mscorlib" or "FinanceApp.BuildingBlocks.Contracts"))
            .ToList();
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Contracts references", illegal);
    }

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Inner_rings_never_reference_any_Adapters_assembly(string module)
    {
        foreach (var layer in new[] { "Domain", "Application", "Contracts" })
        {
            var illegal = Arch.ReferencedNames(Arch.Load(module, layer))
                .Where(name => name.EndsWith(".Adapters", StringComparison.Ordinal))
                .ToList();
            Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.{layer} references", illegal);
        }
    }
}

public class AT02_ModuleIsolationTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void A_module_reaches_other_modules_only_through_Contracts(string module)
    {
        var forbidden = Arch.Modules.Where(name => name != module).SelectMany(name => new[]
        {
            $"FinanceApp.{name}.Domain",
            $"FinanceApp.{name}.Application",
            $"FinanceApp.{name}.Adapters"
        }).ToArray();

        foreach (var layer in new[] { "Domain", "Application", "Adapters", "Contracts" })
        {
            var result = Types.InAssembly(Arch.Load(module, layer)).ShouldNot()
                .HaveDependencyOnAny(forbidden)
                .GetResult();
            Arch.Check(Rules.AT02, result, $"{module}.{layer}");
        }
    }
}

public class AT03_SliceIndependenceTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void No_slice_references_a_sibling_slice(string module)
    {
        var slices = new[] { "Application", "Adapters" }
            .SelectMany(layer => Arch.Load(module, layer).GetTypes())
            .Select(type => type.Namespace)
            .Where(ns => ns is not null && ns.Contains(".Slices.", StringComparison.Ordinal))
            .Select(ns => ns!.Split(".Slices.", 2)[1].Split('.')[0])
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        foreach (var layer in new[] { "Application", "Adapters" })
        {
            foreach (var slice in slices)
            {
                var siblings = slices.Where(name => name != slice).SelectMany(name => new[]
                {
                    $"FinanceApp.{module}.Application.Slices.{name}",
                    $"FinanceApp.{module}.Adapters.Slices.{name}"
                }).ToArray();
                if (siblings.Length == 0)
                {
                    continue;
                }

                var result = Types.InAssembly(Arch.Load(module, layer)).That()
                    .ResideInNamespace($"FinanceApp.{module}.{layer}.Slices.{slice}")
                    .ShouldNot()
                    .HaveDependencyOnAny(siblings)
                    .GetResult();
                Arch.Check(Rules.AT03, result, $"{module} slice {slice} ({layer})");
            }
        }
    }
}

public class AT06_ScopeTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_query_handler_is_scoped_or_explicitly_unscoped(string module)
    {
        var allow = Arch.AllowList("spec/security/unscoped-queries.txt").ToHashSet(StringComparer.Ordinal);
        var handlers = Arch.Load(module, "Adapters").GetTypes()
            .Where(type => type is { IsAbstract: false, IsNested: false } && type.Name.EndsWith("QueryHandler", StringComparison.Ordinal))
            .ToList();

        foreach (var handler in handlers)
        {
            var scoped = Implements(handler, typeof(IScopedQueryHandler<,>));
            var unscoped = Implements(handler, typeof(IUnscopedQueryHandler<,>));
            Arch.Check(
                Rules.AT06,
                scoped ^ unscoped,
                handler.FullName!,
                ["implement exactly one of IScopedQueryHandler / IUnscopedQueryHandler"]);
            if (!unscoped)
            {
                var sourcePath = Directory.EnumerateFiles(Repo.Path($"src/Modules/{module}"), handler.Name + ".cs", SearchOption.AllDirectories).FirstOrDefault();
                if (sourcePath is not null && File.ReadAllText(sourcePath).Contains("Transaction", StringComparison.Ordinal))
                {
                    var source = File.ReadAllText(sourcePath);
                    Arch.Check(Rules.AT06, source.Contains("ApplyCategories", StringComparison.Ordinal), handler.FullName!, ["transaction query must call scope.ApplyCategories so a missing grant hides the row"]);
                }

                continue;
            }

            var reason = handler.GetCustomAttribute<UnscopedAttribute>()?.Reason;
            Arch.Check(Rules.AT06, !string.IsNullOrWhiteSpace(reason), handler.FullName!, ["missing [Unscoped(\"reason\")]"]);
            Arch.Check(Rules.AT06, allow.Contains(handler.FullName!), handler.FullName!, ["not listed in spec/security/unscoped-queries.txt"]);
        }
    }

    private static bool Implements(Type type, Type open) =>
        type.GetInterfaces().Any(iface => iface.IsGenericType && iface.GetGenericTypeDefinition() == open);

    [Fact]
    public void The_request_scope_loads_grants_and_does_not_use_the_wide_open_helper()
    {
        var infra = File.ReadAllText(Repo.Path("src/BuildingBlocks/FinanceApp.BuildingBlocks.Infrastructure/FinanceInfrastructure.cs"));
        var identity = File.ReadAllText(Repo.Path("src/Modules/Identity/FinanceApp.Identity.Adapters/IdentityModule.cs"));
        var provider = File.ReadAllText(Repo.Path("src/Modules/Identity/FinanceApp.Identity.Adapters/ComposedAccessScopeProvider.cs"));
        Arch.Check(Rules.AT06, !infra.Contains("AccessScope.ForUser", StringComparison.Ordinal), "FinanceInfrastructure", ["ForUser grants rights without shares"]);
        Arch.Check(Rules.AT06, identity.Contains("ComposedAccessScopeProvider", StringComparison.Ordinal), "IdentityModule", ["register ComposedAccessScopeProvider"]);
        Arch.Check(Rules.AT06, provider.Contains("ForUserAsync", StringComparison.Ordinal) && provider.Contains("FindByIdAsync", StringComparison.Ordinal), "ComposedAccessScopeProvider", ["load account shares and category grants"]);
    }
}

public class AT11_CrossSchemaSqlTests
{
    private static readonly Dictionary<string, string> Schemas = new(StringComparer.Ordinal)
    {
        ["Ledger"] = "ledger",
        ["Categorisation"] = "categorisation",
        ["Identity"] = "identity",
        ["Reporting"] = "reporting",
        ["Documents"] = "documents",
        ["Tax"] = "tax"
    };

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void A_module_touches_only_its_own_schema(string module)
    {
        var others = string.Join("|", Schemas.Where(pair => pair.Key != module).Select(pair => pair.Value));
        var sql = new Regex($@"\b(FROM|JOIN|UPDATE|INTO|MERGE|DELETE\s+FROM)\s+\[?({others})\]?\.", RegexOptions.IgnoreCase);
        var root = Repo.Path($"src/Modules/{module}");
        var hits = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .Where(file => sql.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Repo.Root, file))
            .ToList();
        Arch.Check(Rules.AT11, hits.Count == 0, module, hits);
    }
}

public class AT14_SliceShapeTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_slice_has_the_standard_files_and_a_test(string module)
    {
        var missing = SliceShape.Missing(module, Repo.Root);
        foreach (var (slice, kind, files) in missing)
        {
            Arch.Check(Rules.AT14, kind != "", $"{module}/{slice}", ["no command, query or event handler file"]);
            Arch.Check(Rules.AT14, files.Count == 0, $"{module}/{slice} ({kind} slice) is missing files", files);
        }
    }
}

public static class SliceShape
{
    public static IReadOnlyList<(string Slice, string Kind, List<string> Missing)> Missing(string module, string root)
    {
        var appSlices = Path.Combine(root, "src", "Modules", module, $"FinanceApp.{module}.Application", "Slices");
        if (!Directory.Exists(appSlices))
        {
            return [];
        }

        var found = new List<(string, string, List<string>)>();
        foreach (var dir in Directory.GetDirectories(appSlices))
        {
            var name = Path.GetFileName(dir);
            var adapters = Path.Combine(root, "src", "Modules", module, $"FinanceApp.{module}.Adapters", "Slices", name);
            bool Has(string folder, string file) => File.Exists(Path.Combine(folder, file));
            var kind = Has(dir, $"{name}Command.cs") ? "command"
                : Has(dir, $"{name}Query.cs") ? "query"
                : name.StartsWith("On", StringComparison.Ordinal) && Has(dir, $"{name}Handler.cs") ? "event"
                : "";
            var missing = new List<string>();
            void Need(string folder, string file)
            {
                if (!Has(folder, file))
                {
                    missing.Add(Path.Combine(folder, file));
                }
            }

            if (kind == "command")
            {
                Need(dir, $"{name}Validator.cs");
                Need(dir, $"{name}CommandHandler.cs");
                Need(adapters, $"{name}Endpoint.cs");
            }

            if (kind == "query")
            {
                Need(dir, $"{name}Validator.cs");
                Need(adapters, $"{name}QueryHandler.cs");
                Need(adapters, $"{name}Endpoint.cs");
            }

            var testProject = kind == "query" ? "Adapters.IntegrationTests" : "Application.Tests";
            if (kind != "")
            {
                Need(Path.Combine(root, "tests", "Modules", module, testProject, "Slices", name), $"{name}Tests.cs");
            }

            found.Add((name, kind, missing));
        }

        return found;
    }
}

public class AT15_AggregatePerCommandTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_command_and_event_handler_works_through_the_domain(string module)
    {
        var assembly = Arch.Load(module, "Application");
        var handlers = assembly.GetTypes()
            .Where(type => !type.IsAbstract && (type.Name.EndsWith("CommandHandler", StringComparison.Ordinal)
                || Regex.IsMatch(type.Name, "^On\\w+Handler$")))
            .Select(type => type.Name)
            .ToList();
        if (handlers.Count == 0)
        {
            return;
        }

        var commands = Types.InAssembly(assembly).That().AreNotAbstract().And().HaveNameEndingWith("CommandHandler")
            .Should().HaveDependencyOn($"FinanceApp.{module}.Domain").GetResult();
        Arch.Check(Rules.AT15, commands, $"{module}.Application command handlers");

        var events = Types.InAssembly(assembly).That().AreNotAbstract().And().HaveNameMatching("^On\\w+Handler$")
            .Should().HaveDependencyOn($"FinanceApp.{module}.Domain").GetResult();
        if (assembly.GetTypes().Any(type => Regex.IsMatch(type.Name, "^On\\w+Handler$")))
        {
            Arch.Check(Rules.AT15, events, $"{module}.Application event handlers");
        }
    }
}

public class AT16_ModuleDocsTests
{
    private static readonly string[] Headings = ["Purpose", "Public contracts", "Invariants", "Events in", "Events out", "Slices"];

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Module_has_README_and_AGENTS_with_required_headings(string module)
    {
        var dir = Repo.Path($"src/Modules/{module}");
        var missingFiles = new[] { "README.md", "AGENTS.md" }.Where(file => !File.Exists(Path.Combine(dir, file))).ToList();
        Arch.Check(Rules.AT16, missingFiles.Count == 0, $"{module} is missing files", missingFiles);

        var readme = File.ReadAllText(Path.Combine(dir, "README.md"));
        var missing = Headings.Where(heading => string.IsNullOrWhiteSpace(Section(readme, heading))).ToList();
        Arch.Check(Rules.AT16, missing.Count == 0, $"{module}/README.md is missing or has empty sections", missing);
    }

    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void README_lists_the_events_the_module_publishes_and_consumes(string module)
    {
        var readme = File.ReadAllText(Repo.Path($"src/Modules/{module}/README.md"));
        var published = Arch.Load(module, "Contracts").GetTypes()
            .Where(type => type.IsPublic && (type.Namespace ?? "").EndsWith(".Events", StringComparison.Ordinal) && type.Name.EndsWith("Event", StringComparison.Ordinal))
            .Select(type => type.Name);
        var unlistedOut = published.Where(name => !Section(readme, "Events out").Contains(name, StringComparison.Ordinal)).ToList();
        Arch.Check(Rules.AT16, unlistedOut.Count == 0, $"{module}/README.md 'Events out' omits", unlistedOut);

        var consumed = Arch.Load(module, "Application").GetTypes()
            .Where(type => Regex.IsMatch(type.Name, "^On\\w+Handler$"))
            .Select(type => Regex.Match(type.Name, "^On(\\w+)Handler$").Groups[1].Value);
        var unlistedIn = consumed.Where(name => !Section(readme, "Events in").Contains(name, StringComparison.Ordinal)).ToList();
        Arch.Check(Rules.AT16, unlistedIn.Count == 0, $"{module}/README.md 'Events in' omits", unlistedIn);
    }

    [Fact]
    public void Golden_examples_exist_and_are_registered()
    {
        var lines = File.ReadAllLines(Repo.Path("spec/golden-examples.md"))
            .Select(line => (Line: line, Match: Regex.Match(line, "^- `(\\w+)/(\\w+)`")))
            .Where(row => row.Match.Success)
            .ToList();
        Arch.Check(Rules.AT16, lines.Count >= 5, "spec/golden-examples.md", ["fewer than 5 golden slices registered"]);

        var missing = lines
            .Where(row => !row.Line.Contains("planned", StringComparison.OrdinalIgnoreCase))
            .Select(row => (Module: row.Match.Groups[1].Value, Slice: row.Match.Groups[2].Value))
            .Where(row => !Directory.Exists(Repo.Path($"src/Modules/{row.Module}/FinanceApp.{row.Module}.Application/Slices/{row.Slice}")))
            .Select(row => $"{row.Module}/{row.Slice}")
            .ToList();
        Arch.Check(Rules.AT16, missing.Count == 0, "golden examples that no longer exist", missing);
    }

    internal static string Section(string markdown, string heading)
    {
        var match = Regex.Match(
            markdown,
            $@"^##\s+{Regex.Escape(heading)}\s*$(.*?)(?=^##\s|\z)",
            RegexOptions.Multiline | RegexOptions.Singleline);
        return match.Success ? match.Groups[1].Value : "";
    }
}

public class AT17_OutboxDisciplineTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Module_code_never_uses_the_dispatcher_or_bus_directly(string module)
    {
        foreach (var layer in new[] { "Domain", "Application", "Adapters" })
        {
            var result = Types.InAssembly(Arch.Load(module, layer)).ShouldNot()
                .HaveDependencyOn("FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch")
                .GetResult();
            Arch.Check(Rules.AT17, result, $"{module}.{layer}");
        }
    }
}

public class AT18_NoFrequentTimerTests
{
    internal static readonly Regex AtMostDaily = new(@"^\d+ \d+ \d+ (\*|\d+) (\*|\d+) (\*|\d)$", RegexOptions.Compiled);

    [Fact]
    public void Timer_triggers_in_Host_Api_run_at_most_once_a_day()
    {
        var schedules = Assembly.Load("FinanceApp.Host.Api").GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(method => method.GetParameters())
            .Select(parameter => parameter.GetCustomAttribute<Microsoft.Azure.Functions.Worker.TimerTriggerAttribute>())
            .Where(attribute => attribute is not null)
            .Select(attribute => attribute!.Schedule)
            .ToList();
        var tooFrequent = schedules.Where(schedule => !AtMostDaily.IsMatch(schedule)).ToList();
        Arch.Check(Rules.AT18, tooFrequent.Count == 0, "Host.Api timer schedules", tooFrequent);
    }

    [Fact]
    public void No_in_process_pollers_exist()
    {
        var assemblies = Directory.GetFiles(AppContext.BaseDirectory, "FinanceApp.*.dll")
            .Select(Assembly.LoadFrom)
            .ToList();
        var result = Types.InAssemblies(assemblies)
            .That()
            .DoNotResideInNamespace("FinanceApp.ArchitectureTests")
            .And().DoNotResideInNamespace("Canaries")
            .ShouldNot()
            .HaveDependencyOnAny(
                "System.Threading.PeriodicTimer",
                "System.Threading.Timer",
                "System.Timers.Timer",
                "Microsoft.Extensions.Hosting.BackgroundService",
                "Microsoft.Extensions.Hosting.IHostedService")
            .GetResult();
        Arch.Check(Rules.AT18, result, "FinanceApp assemblies");
    }
}

public class AT19_AccountScopeTests
{
    [Theory]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Account_scoped_query_handlers_apply_account_access(string module)
    {
        var allow = Arch.AllowList("spec/security/unscoped-accounts.txt").ToHashSet(StringComparer.Ordinal);
        var root = Repo.Path($"src/Modules/{module}");
        if (!Directory.Exists(root))
        {
            return;
        }

        var offenders = Directory.EnumerateFiles(root, "*QueryHandler.cs", SearchOption.AllDirectories)
            .Where(file => Arch.Accountish.IsMatch(Path.GetFileName(file)) || Arch.Accountish.IsMatch(File.ReadAllText(file)))
            .Where(file => !Arch.ApplyAccount.IsMatch(File.ReadAllText(file)))
            .Where(file => !allow.Contains(Path.GetFileNameWithoutExtension(file)))
            .Select(file => Path.GetRelativePath(Repo.Root, file))
            .ToList();
        Arch.Check(Rules.AT19, offenders.Count == 0, $"{module} query handlers missing account scope", offenders);
    }
}

public class AT10_ProjectFileTests
{
    [Theory]
    [Trait("Tier", "2")]
    [MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Domain_projects_have_no_packages_and_only_BuildingBlocksDomain(string module)
    {
        var document = XDocument.Load(Repo.Path($"src/Modules/{module}/FinanceApp.{module}.Domain/FinanceApp.{module}.Domain.csproj"));
        var packages = document.Descendants().Where(element => element.Name.LocalName == "PackageReference").ToList();
        Assert.Empty(packages);
        foreach (var reference in document.Descendants().Where(element => element.Name.LocalName == "ProjectReference"))
        {
            var include = reference.Attribute("Include")!.Value.Replace('\\', '/');
            Assert.EndsWith("FinanceApp.BuildingBlocks.Domain.csproj", include, StringComparison.Ordinal);
        }
    }
}
