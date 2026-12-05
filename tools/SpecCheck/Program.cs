using System.Text.RegularExpressions;

var root = FindRoot();
var fixIndex = args.Contains("--fix-index");
var failures = new List<string>();

CompareAdrs(root, failures);
CheckAccepted(root, failures);
CheckModuleDocs(root, failures);
CheckGolden(root, failures);
CheckOpenApi(root, failures);
CheckSecurity(root, failures);
if (!File.Exists(Path.Combine(root, "spec", "CHANGELOG.md")))
{
    failures.Add("spec/CHANGELOG.md is missing.");
}

var agents = File.ReadAllText(Path.Combine(root, "AGENTS.md"));
if (!agents.Contains("R-01", StringComparison.Ordinal) || !agents.Contains("AT-01", StringComparison.Ordinal))
{
    failures.Add("AGENTS.md no longer cites R-01 and AT-01.");
}

if (fixIndex)
{
    WriteSliceIndex(root);
}

if (failures.Count > 0)
{
    Console.Error.WriteLine("SpecCheck failed:");
    foreach (var failure in failures)
    {
        Console.Error.WriteLine(" - " + failure);
    }

    return 1;
}

Console.WriteLine("SpecCheck passed.");
return 0;

static void CompareAdrs(string root, List<string> failures)
{
    var spec = Directory.GetFiles(Path.Combine(root, "spec", "adr"), "*.md").Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
    var docs = Directory.GetFiles(Path.Combine(root, "docs", "adr"), "*.md").Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
    if (!spec.SequenceEqual(docs))
    {
        failures.Add("spec/adr and docs/adr do not list the same files.");
        return;
    }

    if (spec.Length < 15 || !spec.Contains("0015-drive-document-storage.md"))
    {
        failures.Add($"Expected ADR-0015 and at least 15 ADR files, found {spec.Length}.");
    }

    foreach (var name in spec)
    {
        var left = File.ReadAllText(Path.Combine(root, "spec", "adr", name!));
        var right = File.ReadAllText(Path.Combine(root, "docs", "adr", name!));
        if (!string.Equals(left, right, StringComparison.Ordinal))
        {
            failures.Add($"ADR copies differ: {name}");
        }
    }
}

static void CheckAccepted(string root, List<string> failures)
{
    foreach (var file in Directory.GetFiles(Path.Combine(root, "spec", "adr"), "*.md"))
    {
        var text = File.ReadAllText(file);
        if (!text.Contains("Status: Accepted", StringComparison.Ordinal) || !text.Contains("2026-12-05", StringComparison.Ordinal))
        {
            failures.Add($"{Path.GetFileName(file)} must be Accepted on 2026-12-05.");
        }
    }
}

static void CheckModuleDocs(string root, List<string> failures)
{
    var headings = new[] { "## Purpose", "## Public contracts", "## Invariants", "## Events in", "## Events out", "## Slices" };
    foreach (var module in new[] { "Ledger", "Categorisation", "Identity", "Reporting", "Documents" })
    {
        var readme = Path.Combine(root, "src", "Modules", module, "README.md");
        var agents = Path.Combine(root, "src", "Modules", module, "AGENTS.md");
        if (!File.Exists(readme) || !File.Exists(agents))
        {
            failures.Add($"{module} is missing README.md or AGENTS.md.");
            continue;
        }

        var text = File.ReadAllText(readme);
        foreach (var heading in headings)
        {
            if (!text.Contains(heading, StringComparison.Ordinal))
            {
                failures.Add($"{module}/README.md is missing {heading}.");
            }
        }
    }
}

static void CheckGolden(string root, List<string> failures)
{
    var lines = File.ReadAllLines(Path.Combine(root, "spec", "golden-examples.md"));
    var matches = lines.Select(line => (line, Regex.Match(line, "^- `(\\w+)/(\\w+)`"))).Where(row => row.Item2.Success).ToList();
    if (matches.Count < 5)
    {
        failures.Add("spec/golden-examples.md registers fewer than 5 slices.");
    }

    foreach (var (line, match) in matches.Where(row => !row.line.Contains("planned", StringComparison.OrdinalIgnoreCase)))
    {
        var module = match.Groups[1].Value;
        var slice = match.Groups[2].Value;
        var dir = Path.Combine(root, "src", "Modules", module, $"FinanceApp.{module}.Application", "Slices", slice);
        if (!Directory.Exists(dir))
        {
            failures.Add($"Golden slice {module}/{slice} is not marked planned and has no folder.");
        }
    }
}

static void CheckOpenApi(string root, List<string> failures)
{
    var path = Path.Combine(root, "spec", "api", "openapi.json");
    if (!File.Exists(path))
    {
        failures.Add("spec/api/openapi.json is missing.");
        return;
    }

    var text = File.ReadAllText(path);
    if (!text.Contains("\"/accounts\"", StringComparison.Ordinal)
        || !text.Contains("\"get\"", StringComparison.Ordinal)
        || !text.Contains("\"post\"", StringComparison.Ordinal))
    {
        failures.Add("spec/api/openapi.json must describe GET and POST /accounts.");
    }
}

static void CheckSecurity(string root, List<string> failures)
{
    foreach (var name in new[] { "unscoped-queries.txt", "unscoped-accounts.txt" })
    {
        if (!File.Exists(Path.Combine(root, "spec", "security", name)))
        {
            failures.Add($"spec/security/{name} is missing.");
        }
    }
}

static void WriteSliceIndex(string root)
{
    var tests = Directory.GetFiles(Path.Combine(root, "tests", "Modules", "Ledger"), "*Tests.cs", SearchOption.AllDirectories);
    var methods = tests.SelectMany(file => Regex.Matches(File.ReadAllText(file), @"public async Task (\w+)\(").Select(match => match.Groups[1].Value)
        .Concat(Regex.Matches(File.ReadAllText(file), @"public void (\w+)\(").Select(match => match.Groups[1].Value)))
        .Distinct()
        .OrderBy(name => name, StringComparer.Ordinal);
    var dir = Path.Combine(root, "spec", "generated", "slices");
    Directory.CreateDirectory(dir);
    var body = "# Ledger slices\n\nGenerated by `dotnet run --project tools/SpecCheck -- --fix-index`. Do not edit by hand.\n\n"
        + string.Join("\n", methods.Select(name => "- " + name))
        + "\n";
    File.WriteAllText(Path.Combine(dir, "Ledger.md"), body);
    Console.WriteLine("Wrote spec/generated/slices/Ledger.md");
}

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "FinanceApp.sln")))
    {
        dir = dir.Parent;
    }

    return dir?.FullName ?? throw new InvalidOperationException("FinanceApp.sln was not found.");
}
