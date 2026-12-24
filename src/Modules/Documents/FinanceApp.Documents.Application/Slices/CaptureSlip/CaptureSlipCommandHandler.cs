using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

internal sealed class CaptureSlipCommandHandler(
    ISlipStore slips,
    ICurrentUser user,
    IIdGenerator ids,
    IClock clock,
    IAllocationWriter allocations,
    ICategorisationQueries chart)
    : ICommandHandler<CaptureSlipCommand, CaptureSlipResult>
{
    public async Task<Result<CaptureSlipResult>> Handle(CaptureSlipCommand command, CancellationToken cancellationToken)
    {
        var captured = command.CapturedOn ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        if (!string.IsNullOrWhiteSpace(command.FileHash))
        {
            var sameBytes = await slips.FindByFileHashAsync(user.Id.Value, command.FileHash, cancellationToken);
            if (sameBytes is not null)
            {
                return new CaptureSlipResult(sameBytes.Id.Value, sameBytes.Lines.Count, true);
            }
        }

        var candidates = await slips.FindCandidatesAsync(user.Id.Value, command.Total, captured, cancellationToken);
        var existing = candidates.FirstOrDefault(slip => PurchaseIdentity.SamePurchase(
            slip.Supplier, slip.CapturedOn, slip.Total, slip.CardLast4,
            command.Supplier, captured, command.Total, command.CardLast4 ?? command.PaymentLast4));
        if (existing is not null)
        {
            return await MergeAsync(existing, command, cancellationToken);
        }

        var lines = command.Lines.Select(line => (ids.NewGuid(), line.Text, line.Amount)).ToArray();
        var pages = (command.Pages ?? []).Select(page => (ids.NewGuid(), page.PageNumber, page.Role)).ToArray();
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
            command.PaymentLast4,
            command.FileHash);
        if (slip.IsFailure)
        {
            return slip.Error;
        }

        await slips.AddAsync(slip.Value, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new CaptureSlipResult(slip.Value.Id.Value, slip.Value.Lines.Count, false);
    }

    private async Task<Result<CaptureSlipResult>> MergeAsync(Slip existing, CaptureSlipCommand command, CancellationToken cancellationToken)
    {
        var pages = (command.Pages ?? []).Select(page => (ids.NewGuid(), page.PageNumber, page.Role, command.FileHash)).ToArray();
        var paymentOnly = command.Lines.Count == 0 || (command.Pages ?? []).All(page => string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase));
        Result<Slip> merged;
        if (paymentOnly)
        {
            if (existing.HasPaymentPage && (string.IsNullOrWhiteSpace(command.FileHash) || existing.AlreadyHasPage(command.FileHash, "payment")))
            {
                return new CaptureSlipResult(existing.Id.Value, existing.Lines.Count, true);
            }

            merged = existing.AttachPayment(command.CardLast4 ?? command.PaymentLast4, command.PaymentAmount ?? command.Total, pages, command.FileId);
        }
        else if (existing.HasItemisedLines)
        {
            return new CaptureSlipResult(existing.Id.Value, existing.Lines.Count, true);
        }
        else
        {
            var lines = command.Lines.Select(line => (ids.NewGuid(), line.Text, line.Amount)).ToArray();
            merged = existing.AttachInvoice(lines, pages, command.Vat, command.Discount, command.Partial, ids.NewGuid(), command.FileId);
            if (merged.IsSuccess && (command.Pages ?? []).Any(page => string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase)))
            {
                merged = existing.AttachPayment(command.CardLast4 ?? command.PaymentLast4, command.PaymentAmount ?? command.Total, pages, command.FileId);
            }
        }

        if (merged.IsFailure)
        {
            return merged.Error;
        }

        if (existing.MatchedTransactionId is Guid transactionId)
        {
            var error = await SlipAllocation.ReplaceAsync(existing, transactionId, allocations, chart, cancellationToken);
            if (error is not null)
            {
                return new Error("Documents.Slip.Split", error);
            }
        }

        await slips.SaveAsync(existing, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new CaptureSlipResult(existing.Id.Value, existing.Lines.Count, false);
    }
}
