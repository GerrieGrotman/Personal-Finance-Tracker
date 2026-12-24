using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.AttachSlipPages;

public class AttachSlipPagesTests
{
    [Fact]
    public void Attaching_pages_skips_a_duplicate_payment_page()
    {
        var slip = Slip.Capture(
            new SlipId(Guid.NewGuid()),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "drive-pdf",
            "Corner Grocer",
            new DateOnly(2026, 7, 1),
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
            "pay-1").Value;

        slip.AddPages([(Guid.NewGuid(), 2, "purchase", "inv-1"), (Guid.NewGuid(), 3, "payment", "pay-2")], "drive-pdf-2");
        Assert.Equal(1, slip.Pages.Count(page => page.Payment));
        Assert.Contains(slip.Pages, page => page.Role == "purchase");
        Assert.Equal("drive-pdf-2", slip.FileId);
    }
}
