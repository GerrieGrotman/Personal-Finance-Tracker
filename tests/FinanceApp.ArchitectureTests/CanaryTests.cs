using System.Text.RegularExpressions;
using NetArchTest.Rules;

namespace FinanceApp.ArchitectureTests;

public class AT13_CanaryTests
{
    [Fact]
    public void Every_tier1_rule_message_names_the_rule_the_reason_and_the_fix()
    {
        foreach (var rule in Rules.Tier1)
        {
            var message = rule.Format("canary", ["ExampleOffender"]);
            Assert.Contains(rule.Id, message);
            Assert.Contains("Why:", message);
            Assert.Contains("Fix:", message);
            Assert.Contains("Read:", message);
        }
    }

    [Fact]
    public void AT01_canary_domain_with_a_database_dependency_is_caught_with_an_actionable_message()
    {
        var result = Types.InAssembly(typeof(Canaries.BadDomain.DomainThatUsesSql).Assembly)
            .That().ResideInNamespace("Canaries.BadDomain")
            .ShouldNot().HaveDependencyOnAny("Microsoft.Data.SqlClient")
            .GetResult();
        Assert.False(result.IsSuccessful);
        var message = Rules.AT01.Format("canary", result.FailingTypeNames);
        Assert.Contains("AT-01", message);
        Assert.Contains("Why:", message);
        Assert.Contains("Fix:", message);
    }

    [Fact]
    public void AT02_canary_cross_module_type_is_caught()
    {
        var result = Types.InAssembly(typeof(Canaries.BadModule.Thief).Assembly)
            .That().ResideInNamespace("Canaries.BadModule")
            .ShouldNot().HaveDependencyOn("Canaries.VictimDomain")
            .GetResult();
        Assert.False(result.IsSuccessful);
        Assert.Contains("Fix:", Rules.AT02.Format("canary", result.FailingTypeNames));
    }

    [Fact]
    public void AT03_canary_sibling_slice_reference_is_caught()
    {
        var result = Types.InAssembly(typeof(Canaries.Application.Slices.SliceA.A).Assembly)
            .That().ResideInNamespace("Canaries.Application.Slices.SliceA")
            .ShouldNot().HaveDependencyOn("Canaries.Application.Slices.SliceB")
            .GetResult();
        Assert.False(result.IsSuccessful);
        Assert.Contains("AT-03", Rules.AT03.Format("canary", result.FailingTypeNames));
    }

    [Fact]
    public void AT06_canary_query_handler_without_a_scope_interface_is_caught()
    {
        var handler = typeof(Canaries.Queries.ListThingsQueryHandler);
        var scoped = handler.GetInterfaces().Any(type => type.IsGenericType && type.Name.StartsWith("IScopedQueryHandler", StringComparison.Ordinal));
        Assert.False(scoped);
        Assert.Contains("Why:", Rules.AT06.Format(handler.FullName!, ["implement exactly one of IScopedQueryHandler / IUnscopedQueryHandler"]));
    }

    [Fact]
    public void AT11_canary_cross_schema_sql_is_caught()
    {
        var sql = new Regex(@"\b(FROM|JOIN|UPDATE|INTO|MERGE|DELETE\s+FROM)\s+\[?(categorisation)\]?\.", RegexOptions.IgnoreCase);
        var text = File.ReadAllText(Repo.Path("tests/FinanceApp.ArchitectureTests.Canaries/fixtures/BadSql.cs"));
        Assert.Matches(sql, text);
        Assert.Contains("Fix:", Rules.AT11.Format("canary", ["BadSql.cs"]));
    }

    [Fact]
    public void AT14_canary_slice_missing_its_handler_is_caught()
    {
        var missing = SliceShape.Missing("Incomplete", Repo.Path("tests/FinanceApp.ArchitectureTests.Canaries/fixtures"));
        Assert.Contains(missing, row => row.Missing.Count > 0);
        var message = Rules.AT14.Format("canary", missing.SelectMany(row => row.Missing));
        Assert.Contains("AT-14", message);
        Assert.Contains("dotnet new finance-slice", message);
        Assert.Contains("Why:", message);
        Assert.Contains("Fix:", message);
    }

    [Fact]
    public void AT15_canary_command_handler_without_a_domain_is_caught()
    {
        var result = Types.InAssembly(typeof(Canaries.Application.RenameCommandHandler).Assembly)
            .That().HaveNameEndingWith("CommandHandler")
            .Should().HaveDependencyOn("FinanceApp.Canary.Domain")
            .GetResult();
        Assert.False(result.IsSuccessful);
        Assert.Contains("AT-15", Rules.AT15.Format("canary", result.FailingTypeNames));
    }

    [Fact]
    public void AT16_canary_readme_missing_a_heading_is_caught()
    {
        var readme = File.ReadAllText(Repo.Path("tests/FinanceApp.ArchitectureTests.Canaries/fixtures/IncompleteModule/README.md"));
        Assert.True(string.IsNullOrWhiteSpace(AT16_ModuleDocsTests.Section(readme, "Invariants")));
        Assert.Contains("Why:", Rules.AT16.Format("canary", ["Invariants"]));
    }

    [Fact]
    public void AT17_canary_direct_dispatcher_use_is_caught()
    {
        var result = Types.InAssembly(typeof(Canaries.Adapters.Sneaky).Assembly)
            .That().ResideInNamespace("Canaries.Adapters")
            .ShouldNot().HaveDependencyOn("FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch")
            .GetResult();
        Assert.False(result.IsSuccessful);
        Assert.Contains("Fix:", Rules.AT17.Format("canary", result.FailingTypeNames));
    }

    [Fact]
    public void AT18_canary_five_minute_timer_is_rejected()
    {
        Assert.DoesNotMatch(AT18_NoFrequentTimerTests.AtMostDaily, "0 */5 * * * *");
        Assert.Matches(AT18_NoFrequentTimerTests.AtMostDaily, "0 0 3 * * *");
        Assert.Contains("AT-18", Rules.AT18.Format("canary", ["0 */5 * * * *"]));
    }

    [Fact]
    public void AT19_canary_account_query_without_ApplyTo_account_is_caught()
    {
        var text = File.ReadAllText(Repo.Path("tests/FinanceApp.ArchitectureTests.Canaries/fixtures/ListTransactionsQueryHandler.cs"));
        Assert.Matches(Arch.Accountish, text);
        Assert.DoesNotMatch(Arch.ApplyAccount, text);
        Assert.Contains("AT-19", Rules.AT19.Format("canary", ["ListTransactionsQueryHandler"]));
        Assert.Contains("Why:", Rules.AT19.Format("canary", ["ListTransactionsQueryHandler"]));
        Assert.Contains("Fix:", Rules.AT19.Format("canary", ["ListTransactionsQueryHandler"]));
    }
}
