namespace FinanceApp.Ledger.Contracts.Api;

public sealed record AddCardRequest(Guid AccountId, string Last4, string Label);

public sealed record AddCardResponse(Guid CardId);

public sealed record CardListItemDto(Guid CardId, Guid AccountId, string Masked, string Label, Guid OwnerId);

public sealed record ImportTransactionRequest(
    DateOnly Date,
    TimeOnly? Time,
    string? TimeSource,
    string Description,
    decimal Amount,
    decimal Balance,
    string? CardLast4 = null,
    string? Channel = null,
    string? Kind = null,
    Guid? AccountingAccountId = null,
    string? CategoryName = null,
    bool CapitalGains = false,
    string? WorkNote = null,
    Guid? TransferLinkId = null,
    decimal? PrintedBalance = null);

public sealed record ExistingStatementFileRequest(
    string Provider,
    string FileId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? Sha256 = null);

public sealed record ImportStatementRequest(
    Guid AccountId,
    IReadOnlyList<ImportTransactionRequest> Transactions,
    DateOnly? ClosingDate = null,
    decimal? ClosingBalance = null,
    int? StatementNumber = null,
    decimal? OpeningBalance = null,
    string? FileName = null,
    string? ContentType = null,
    string? ContentBase64 = null,
    DateOnly? PeriodFrom = null,
    DateOnly? PeriodTo = null,
    string? FileBase64 = null,
    ExistingStatementFileRequest? ExistingFile = null,
    string? Source = null);

public sealed record StatementListItemDto(
    Guid StatementId,
    Guid AccountId,
    string AccountName,
    int? StatementNumber,
    DateOnly ClosingDate,
    decimal? OpeningBalance,
    decimal ClosingBalance,
    bool HasFile,
    string? FileName,
    string? ContentType,
    long? ByteSize);

public sealed record ImportStatementResponse(int Added, int AlreadyThere, Guid? StatementId = null, int AllocatedCount = 0);

public sealed record TransactionListItemDto(
    Guid TransactionId,
    Guid AccountId,
    DateOnly Date,
    TimeOnly? Time,
    string TimeSource,
    string Description,
    decimal Amount,
    decimal Balance,
    Guid OwnerId,
    Guid? CategoryId,
    bool StaffPayment = false,
    string? WorkNote = null,
    decimal AllocatedPercent = 100,
    decimal RemainingPercent = 0);

public sealed record AllocationItemDto(Guid ChartId, decimal Amount, decimal? Percentage, string? Note);

public sealed record TransactionDetailDto(
    Guid TransactionId,
    Guid AccountId,
    DateOnly Date,
    string Description,
    decimal Amount,
    Guid? CategoryId,
    bool StaffPayment,
    string? WorkNote,
    decimal AllocatedPercent,
    decimal RemainingPercent,
    IReadOnlyList<AllocationItemDto> Allocations);

public sealed record ShareAccountRequest(Guid AccountId, Guid GranteeUserId, string Level);

public sealed record RecordBalanceRequest(Guid AccountId, DateOnly Date, decimal Balance);

public sealed record TransactionExportRow(
    Guid TransactionId,
    Guid AccountId,
    Guid OwnerId,
    DateOnly Date,
    TimeOnly? Time,
    string TimeSource,
    string Description,
    decimal Amount,
    decimal Balance,
    Guid? CategoryId);
