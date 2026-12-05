using FinanceApp.Identity.Application.Ports;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Identity.Adapters.Google;

/// <summary>
/// Validates a Google ID token when Auth:Google:ClientId is set.
/// The audience is that client id. No secret is read from configuration.
/// </summary>
internal sealed class GoogleIdTokenValidator(IConfiguration configuration) : IIdTokenValidator
{
    public async Task<string?> SubjectAsync(string token, CancellationToken cancellationToken)
    {
        var clientId = configuration["Auth:Google:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId) || token.Count(character => character == '.') != 2)
        {
            return null;
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                token,
                new GoogleJsonWebSignature.ValidationSettings { Audience = [clientId] });
            return string.IsNullOrWhiteSpace(payload.Subject) ? null : payload.Subject;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
