using System.Net.Http.Headers;

namespace FinanceApp.Host.Web;

public sealed class UserSession
{
    public static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid PartnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid FamilyMemberId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public Guid UserId { get; set; } = OwnerId;

    public bool IsAppOwner { get; set; } = true;

    public string AuthMode { get; set; } = "Stub";

    public string? IdToken { get; set; }

    /// <summary>Email or name from the Google token, for display only.</summary>
    public string? DisplayName { get; set; }

    public string? Role { get; set; }

    /// <summary>True in Google mode once the API has accepted a sign-in.</summary>
    public bool IsSignedIn => !IsStub && !string.IsNullOrWhiteSpace(IdToken);

    public void SignOut()
    {
        IdToken = null;
        DisplayName = null;
        Role = null;
        UserId = OwnerId;
        IsAppOwner = true;
        Changed?.Invoke();
    }

    public bool IsStub => string.Equals(AuthMode, "Stub", StringComparison.OrdinalIgnoreCase);

    public event Action? Changed;

    public void Use(Guid id, bool appOwner)
    {
        UserId = id;
        IsAppOwner = appOwner;
        Changed?.Invoke();
    }

    public string RoleLabel => UserId == PartnerId
        ? "partner"
        : UserId == FamilyMemberId
            ? "family member"
            : "owner";
}

public sealed class AuthHeaderHandler(UserSession session) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Remove("X-User-Id");
        request.Headers.Remove("X-App-Owner");
        request.Headers.Authorization = null;
        if (!string.IsNullOrWhiteSpace(session.IdToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.IdToken);
        }
        else if (session.IsStub)
        {
            request.Headers.TryAddWithoutValidation("X-User-Id", session.UserId.ToString());
            request.Headers.TryAddWithoutValidation("X-App-Owner", session.IsAppOwner ? "true" : "false");
        }
        if (!request.Headers.Accept.Any())
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        return base.SendAsync(request, cancellationToken);
    }
}
