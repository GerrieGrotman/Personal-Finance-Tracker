using FinanceApp.Ledger.Application.Ports;

namespace FinanceApp.Ledger.Application.Tests;

/// <summary>Test double. Uses obvious fake values only.</summary>
internal sealed class FakeProtector(bool configured = true) : INumberProtector
{
    public bool IsConfigured => configured;

    public string Protect(string plainNumber) => "fake-protected:" + plainNumber.Length;

    public string Unprotect(string protectedNumber) => "0000000000";
}
