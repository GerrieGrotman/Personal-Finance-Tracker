namespace FinanceApp.Ledger.Application.Ports;

/// <summary>
/// Encrypts full account and card numbers before they are stored, and decrypts them for an explicit reveal.
/// Implementations must never log the numbers.
/// </summary>
internal interface INumberProtector
{
    bool IsConfigured { get; }

    string Protect(string plainNumber);

    string Unprotect(string protectedNumber);
}
