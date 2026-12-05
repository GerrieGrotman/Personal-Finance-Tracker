namespace FinanceApp.BuildingBlocks.Infrastructure.Endpoints;

/// <summary>
/// File bytes do not go through the Functions API (ADR-0012 result, ADR-0015).
/// A direct upload, if one is ever added, stays at or under <see cref="MaxBytes"/>.
/// </summary>
public static class DirectUploadPolicy
{
    public const long MaxBytes = 20L * 1024 * 1024;

    public const string Rejection =
        "The API does not accept file bytes. Upload the file to Drive (scope drive.file) and send the file id.";

    public static bool IsMultipart(string? contentType) =>
        contentType?.Contains("multipart/", StringComparison.OrdinalIgnoreCase) == true;
}
