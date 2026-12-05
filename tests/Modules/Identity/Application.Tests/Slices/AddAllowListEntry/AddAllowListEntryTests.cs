using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Tests.Slices.AddAllowListEntry;

public class AddAllowListEntryTests
{
    [Fact]
    public void An_allow_list_subject_is_not_an_email_address()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "owner@example.com", "Owner");
        Assert.Equal(AccessErrors.SubjectRequired, entry.Error);
    }

    [Fact]
    public void A_member_role_is_stored()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "partner-subject", "member");
        Assert.Equal("Member", entry.Value.Role);
    }
}
