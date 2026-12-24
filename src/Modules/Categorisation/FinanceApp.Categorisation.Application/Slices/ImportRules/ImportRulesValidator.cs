using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ImportRules;

internal sealed class ImportRulesValidator : AbstractValidator<ImportRulesCommand>
{
    public ImportRulesValidator()
    {
        RuleFor(x => x.Rules).NotNull();
        RuleForEach(x => x.Rules).ChildRules(rule =>
        {
            rule.RuleFor(x => x.Pattern).NotEmpty().MaximumLength(80);
        });
    }
}
