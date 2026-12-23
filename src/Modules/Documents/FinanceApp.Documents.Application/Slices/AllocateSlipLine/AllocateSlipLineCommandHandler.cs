using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Slices.AllocateSlipLine;

internal sealed class AllocateSlipLineCommandHandler(ISlipStore slips, ICategorisationApi rules, ICurrentUser user)
    : ICommandHandler<AllocateSlipLineCommand, AllocateSlipLineResult>
{
    public async Task<Result<AllocateSlipLineResult>> Handle(AllocateSlipLineCommand command, CancellationToken cancellationToken)
    {
        var slip = await slips.GetAsync(command.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != user.Id.Value)
        {
            return SlipErrors.FileRequired;
        }

        var line = slip.Line(command.LineId);
        if (line is null)
        {
            return SlipErrors.LineInvalid;
        }

        line.Allocate(command.ChartId);
        await slips.SaveAsync(slip, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        await rules.ProposeItemRuleAsync(line.Text, command.ChartId, cancellationToken);
        return new AllocateSlipLineResult(line.Id, command.ChartId);
    }
}
