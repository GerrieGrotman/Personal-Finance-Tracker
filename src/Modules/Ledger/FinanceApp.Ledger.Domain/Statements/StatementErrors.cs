using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Statements;

internal static class StatementErrors
{
    public static readonly Error FileRequired = new("Ledger.Statement.FileRequired", "A statement file needs a name and content.");
    public static readonly Error FileTooLarge = new("Ledger.Statement.FileTooLarge", "A statement file must be 8 MB or smaller.");
    public static readonly Error FileInvalid = new("Ledger.Statement.FileInvalid", "The statement file content is not valid base64.");
    public static readonly Error StoreNotConfigured = new(
        "Ledger.Statement.StoreNotConfigured",
        "Google Drive is not configured. Set Documents:FileStore=Drive, Drive:FolderId and Drive:AccessToken. The file was not stored.");
    public static readonly Error HeaderRequired = new("Ledger.Statement.HeaderRequired", "A stored statement file needs a closing date and closing balance.");
}
