using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.StoreSlipPdf;

public class StoreSlipPdfTests
{
    [Fact]
    public void A_payment_page_confirms_the_amount_and_does_not_add_a_bought_item()
    {
        var slip = Slip.Capture(
            new SlipId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "drive-pdf",
            "Corner Grocer",
            new DateOnly(2026, 12, 1),
            "slip",
            false,
            30m,
            0m,
            0m,
            [(Guid.NewGuid(), "milk", 10m), (Guid.NewGuid(), "coffee", 12m), (Guid.NewGuid(), "sugar", 8m)],
            false,
            Guid.NewGuid(),
            null,
            [(Guid.NewGuid(), 1, "purchase"), (Guid.NewGuid(), 2, "payment")],
            30m,
            "1001");

        Assert.True(slip.IsSuccess);
        Assert.Equal(3, slip.Value.Lines.Count);
        Assert.Equal("1001", slip.Value.CardLast4);
        Assert.Contains(slip.Value.Pages, page => page.Payment);
    }

    [Fact]
    public void A_payment_amount_that_differs_from_the_slip_total_is_rejected()
    {
        var slip = Slip.Capture(
            new SlipId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "drive-pdf",
            "Corner Grocer",
            new DateOnly(2026, 12, 1),
            "slip",
            false,
            30m,
            0m,
            0m,
            [(Guid.NewGuid(), "milk", 30m)],
            false,
            Guid.NewGuid(),
            null,
            [(Guid.NewGuid(), 1, "purchase"), (Guid.NewGuid(), 2, "payment")],
            28m,
            "1001");

        Assert.True(slip.IsFailure);
        Assert.Equal("Documents.Slip.PaymentMismatch", slip.Error.Code);
    }
}
