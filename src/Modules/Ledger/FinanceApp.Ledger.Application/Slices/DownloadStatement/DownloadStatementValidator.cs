using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.DownloadStatement;

internal sealed class DownloadStatementValidator : AbstractValidator<DownloadStatementQuery>
{
    public DownloadStatementValidator()
    {
        RuleFor(x => x.StatementId).NotEmpty();
    }
}
