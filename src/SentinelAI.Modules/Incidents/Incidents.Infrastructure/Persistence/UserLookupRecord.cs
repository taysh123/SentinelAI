namespace Incidents.Infrastructure.Persistence;

/// <summary>Read-only projection of the users table to resolve an assignee's email for display.</summary>
public sealed class UserLookupRecord
{
    public Guid Id { get; set; }
    public string Email { get; set; } = default!;
}
