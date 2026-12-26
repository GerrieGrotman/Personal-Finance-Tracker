using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Application.Slices.ImportSlipReference;
using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.ImportSlipReference;

public class ImportSlipReferenceTests
{
    [Fact]
    public async Task Importing_the_same_link_twice_skips_the_duplicate()
    {
        var store = new MemorySlips();
        var handler = new ImportSlipReferenceCommandHandler(store, new FixedUser(), new SequenceIds());
        var item = new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 120m, "capital-gain", "1001", "slip-1.pdf", "https://example.test/slips/1", null, "roof", null);

        var first = await handler.Handle(new ImportSlipReferenceCommand([item]), CancellationToken.None);
        var second = await handler.Handle(new ImportSlipReferenceCommand([item]), CancellationToken.None);

        Assert.Equal(1, first.Value.ImportedCount);
        Assert.Equal(1, second.Value.SkippedCount);
        Assert.Single(store.Rows);
        Assert.Equal("https://example.test/slips/1", store.Rows[0].ExternalLink);
    }

    [Fact]
    public async Task A_slip_without_a_supplier_is_rejected()
    {
        var validator = new ImportSlipReferenceValidator();
        var result = await validator.ValidateAsync(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "", 10m, "other", null, "a.pdf", null, null, null, null)
        ]));
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task A_zero_amount_undated_tax_certificate_imports()
    {
        var store = new MemorySlips();
        var handler = new ImportSlipReferenceCommandHandler(store, new FixedUser(), new SequenceIds());
        var result = await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(null, "Tax certificate", 0m, "tax", null, "cert.pdf", "https://example.test/certs/1", null, null, null)
        ]), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.ImportedCount);
        Assert.Equal(0m, store.Rows[0].Total);
        Assert.Equal(new DateOnly(2000, 1, 1), store.Rows[0].CapturedOn);
    }

    [Fact]
    public async Task A_long_notes_field_is_accepted_when_it_fits_the_widened_column()
    {
        var store = new MemorySlips();
        var handler = new ImportSlipReferenceCommandHandler(store, new FixedUser(), new SequenceIds());
        var notes = new string('n', 600);
        var result = await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 12m, "other", null, "slip.pdf", "https://example.test/slips/long", null, notes, null)
        ]), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(notes, store.Rows[0].Notes);
    }

    [Fact]
    public async Task Notes_longer_than_the_column_are_rejected()
    {
        var validator = new ImportSlipReferenceValidator();
        var result = await validator.ValidateAsync(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 12m, "other", null, "slip.pdf", null, null, new string('n', 2001), null)
        ]));
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Importing_a_transaction_id_keeps_the_matched_transaction()
    {
        var store = new MemorySlips();
        var handler = new ImportSlipReferenceCommandHandler(store, new FixedUser(), new SequenceIds());
        var transactionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var result = await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 120m, "capital-gain", "1001", "slip-1.pdf", "https://example.test/slips/1", null, "roof", transactionId)
        ]), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(transactionId, store.Rows[0].MatchedTransactionId);
    }

    [Fact]
    public async Task Reimporting_a_slip_updates_bucket_and_transaction_without_a_duplicate()
    {
        var store = new MemorySlips();
        var handler = new ImportSlipReferenceCommandHandler(store, new FixedUser(), new SequenceIds());
        var firstId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var secondId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 120m, "other", null, "slip-1.pdf", "https://example.test/slips/1", null, null, firstId)
        ]), CancellationToken.None);

        var updated = await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 120m, "capital-gain", null, "slip-1.pdf", "https://example.test/slips/1", null, null, secondId)
        ]), CancellationToken.None);
        var again = await handler.Handle(new ImportSlipReferenceCommand([
            new ImportSlipItem(new DateOnly(2026, 4, 2), "Corner Hardware", 120m, "capital-gain", null, "slip-1.pdf", "https://example.test/slips/1", null, null, secondId)
        ]), CancellationToken.None);

        Assert.Equal(1, updated.Value.ImportedCount);
        Assert.Equal(1, again.Value.SkippedCount);
        Assert.Single(store.Rows);
        Assert.Equal("capital-gain", store.Rows[0].Bucket);
        Assert.Equal(secondId, store.Rows[0].MatchedTransactionId);
    }

    private sealed class FixedUser : ICurrentUser
    {
        public UserId Id { get; } = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

        public bool IsAppOwner => true;
    }

    private sealed class SequenceIds : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }

    private sealed class MemorySlips : ISlipStore
    {
        public List<Slip> Rows { get; } = [];

        public Task AddAsync(Slip slip, CancellationToken cancellationToken)
        {
            Rows.Add(slip);
            return Task.CompletedTask;
        }

        public Task<Slip?> GetAsync(Guid slipId, CancellationToken cancellationToken) =>
            Task.FromResult(Rows.SingleOrDefault(slip => slip.Id.Value == slipId));

        public Task SaveAsync(Slip slip, CancellationToken cancellationToken)
        {
            var index = Rows.FindIndex(row => row.Id == slip.Id);
            if (index >= 0)
            {
                Rows[index] = slip;
            }

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Slip>> ListAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Slip>>(Rows.Where(slip => slip.OwnerId == ownerId).ToArray());

        public Task<SlipMatchSource?> ReadMatchSourceAsync(Guid slipId, CancellationToken cancellationToken) =>
            Task.FromResult<SlipMatchSource?>(null);

        public Task<Slip?> FindByFileHashAsync(Guid ownerId, string fileHash, CancellationToken cancellationToken) =>
            Task.FromResult(Rows.FirstOrDefault(slip => slip.OwnerId == ownerId && slip.FileHash == fileHash));

        public Task<Slip?> FindByContentKeyAsync(Guid ownerId, string contentKey, CancellationToken cancellationToken) =>
            Task.FromResult(Rows.FirstOrDefault(slip => slip.OwnerId == ownerId && (slip.ContentKey == contentKey || slip.ExternalLink == contentKey || slip.ExternalPath == contentKey || slip.FileId == contentKey)));

        public Task<IReadOnlyList<Slip>> FindCandidatesAsync(Guid ownerId, decimal total, DateOnly capturedOn, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Slip>>([]);

        public Task<IReadOnlyList<Slip>> ListUnmatchedAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Slip>>([]);

        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
