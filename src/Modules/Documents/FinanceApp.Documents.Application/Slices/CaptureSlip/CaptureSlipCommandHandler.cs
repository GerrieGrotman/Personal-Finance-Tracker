using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

internal sealed class CaptureSlipCommandHandler(ISlipStore slips, ICurrentUser user, IIdGenerator ids, IClock clock)
    : ICommandHandler<CaptureSlipCommand, CaptureSlipResult>
{
    public async Task<Result<CaptureSlipResult>> Handle(CaptureSlipCommand command, CancellationToken cancellationToken)
    {
        var lines = command.Lines.Select(line => (ids.NewGuid(), line.Text, line.Amount)).ToArray();
        var pages = (command.Pages ?? []).Select(page => (ids.NewGuid(), page.PageNumber, page.Role)).ToArray();
        var captured = command.CapturedOn ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var slip = Slip.Capture(
            new SlipId(ids.NewGuid()),
            user.Id.Value,
            command.FileId,
            command.Supplier,
            captured,
            command.Kind,
            command.Cash,
            command.Total,
            command.Vat,
            command.Discount,
            lines,
            command.Partial,
            ids.NewGuid(),
            command.CardLast4,
            pages,
            command.PaymentAmount,
            command.PaymentLast4);
        if (slip.IsFailure)
        {
            return slip.Error;
        }

        await slips.AddAsync(slip.Value, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new CaptureSlipResult(slip.Value.Id.Value, slip.Value.Lines.Count);
    }
}
