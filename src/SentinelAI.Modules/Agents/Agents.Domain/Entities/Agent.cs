namespace Agents.Domain.Entities;

public sealed class Agent
{
    public Guid           Id             { get; private set; }
    public string         HostId         { get; private set; } = string.Empty;
    public string         HmacSecret     { get; private set; } = string.Empty;
    public string         Status         { get; private set; } = "pending";
    public DateTimeOffset? LastHeartbeat { get; private set; }
    public DateTimeOffset RegisteredAt  { get; private set; }

    private Agent() { }
}
