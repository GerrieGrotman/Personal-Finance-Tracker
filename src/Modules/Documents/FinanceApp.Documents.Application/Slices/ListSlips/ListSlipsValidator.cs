using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.ListSlips;

internal sealed class ListSlipsValidator : AbstractValidator<ListSlipsQuery>
{
    public ListSlipsValidator()
    {
    }
}
