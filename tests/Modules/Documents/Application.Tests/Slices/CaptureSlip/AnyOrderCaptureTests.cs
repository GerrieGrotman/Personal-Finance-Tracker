using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.CaptureSlip;

public class AnyOrderCaptureTests
{
    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateOnly Day = new(2026, 7, 1);

    [Fact]
    public void A_card_machine_slip_creates_a_payment_page_and_no_itemised_lines()
    {
        var slip = PaymentOnly("pay-hash");
        Assert.True(slip.IsSuccess);
        Assert.True(slip.Value.HasPaymentPage);
        Assert.False(slip.Value.HasItemisedLines);
        Assert.Single(slip.Value.Lines);
        Assert.Equal("1001", slip.Value.CardLast4);
        Assert.Equal(30m, slip.Value.Total);
    }

    [Fact]
    public void An_invoice_months_later_attaches_lines_to_the_same_purchase()
    {
        var slip = PaymentOnly("pay-hash").Value;
        slip.Match(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        var attached = slip.AttachInvoice(
            [(Guid.NewGuid(), "milk", 10m), (Guid.NewGuid(), "coffee", 12m), (Guid.NewGuid(), "sugar", 8m)],
            [(Guid.NewGuid(), 1, "purchase", "inv-hash")],
            0m,
            0m,
            false,
            Guid.NewGuid(),
            "drive-pdf-2");

        Assert.True(attached.IsSuccess);
        Assert.Equal(3, slip.Lines.Count);
        Assert.True(slip.HasItemisedLines);
        Assert.True(slip.HasPaymentPage);
        Assert.Equal(2, slip.Pages.Count);
        Assert.True(slip.Linked);
    }

    [Fact]
    public void A_second_photo_of_the_same_card_machine_slip_does_not_add_another_payment_page()
    {
        var slip = PaymentOnly("pay-hash").Value;
        var again = slip.AttachPayment("1001", 30m, [(Guid.NewGuid(), 1, "payment", "pay-hash-2")], "drive-pdf-3");
        Assert.True(again.IsSuccess);
        Assert.Equal(1, slip.Pages.Count(page => page.Payment));
        Assert.Single(slip.Lines);
    }

    [Fact]
    public void The_same_file_hash_is_the_same_purchase_identity_input()
    {
        Assert.True(PurchaseIdentity.SamePurchase("Corner Grocer", Day, 30m, "1001", "Corner Grocer", Day, 30m, "1001"));
        Assert.False(PurchaseIdentity.SamePurchase("Corner Grocer", Day, 30m, "1001", "Other Shop", Day, 30m, "1001"));
    }

    [Fact]
    public void A_statement_ten_days_later_still_matches_the_slip()
    {
        var found = SlipMatch.Suggest(
            30m,
            Day,
            "Corner Grocer",
            "1001",
            [new SlipMatchRow(Guid.NewGuid(), Day.AddDays(10), "Corner Grocer", -30m, "1001")]);
        Assert.Single(found);
    }

    private static FinanceApp.BuildingBlocks.Domain.Result<Slip> PaymentOnly(string hash) =>
        Slip.Capture(
            new SlipId(Guid.NewGuid()),
            Owner,
            "drive-pdf",
            "Corner Grocer",
            Day,
            "slip",
            false,
            30m,
            0m,
            0m,
            [],
            false,
            Guid.NewGuid(),
            "1001",
            [(Guid.NewGuid(), 1, "payment")],
            30m,
            "1001",
            hash);
}
