using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.CaptureSlip;

public class CaptureSlipTests
{
    [Fact]
    public void A_slip_with_no_lines_becomes_one_line_for_the_total()
    {
        var slip = Capture([], partial: false, total: 30m, vat: 0m, discount: 0m);
        Assert.True(slip.IsSuccess);
        Assert.Single(slip.Value.Lines);
        Assert.Equal(30m, slip.Value.Lines[0].Amount);
    }

    [Fact]
    public void Lines_plus_vat_minus_discount_must_equal_the_total()
    {
        var slip = Capture([(Guid.NewGuid(), "milk", 10m)], partial: false, total: 30m, vat: 0m, discount: 0m);
        Assert.True(slip.IsFailure);
        Assert.Equal("Documents.Slip.TotalMismatch", slip.Error.Code);
    }

    [Fact]
    public void A_partial_read_keeps_the_lines_and_adds_a_remainder()
    {
        var slip = Capture([(Guid.NewGuid(), "milk", 10m), (Guid.NewGuid(), "coffee", 12m)], partial: true, total: 30m, vat: 0m, discount: 0m);
        Assert.True(slip.IsSuccess);
        Assert.Equal(3, slip.Value.Lines.Count);
        Assert.Contains(slip.Value.Lines, line => line.Remainder && line.Amount == 8m);
    }

    private static FinanceApp.BuildingBlocks.Domain.Result<Slip> Capture(
        IReadOnlyList<(Guid, string, decimal)> lines,
        bool partial,
        decimal total,
        decimal vat,
        decimal discount) =>
        Slip.Capture(
            new SlipId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            "drive-file",
            "Corner Grocer",
            new DateOnly(2026, 12, 1),
            "slip",
            true,
            total,
            vat,
            discount,
            lines,
            partial,
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"));
}
