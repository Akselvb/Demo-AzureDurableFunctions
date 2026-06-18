namespace Minus1.Demos.AzureDurableFunctions.Models;

// Chaining
public record Registration(string Name, string Email, string Company);
public record Attendee
{
    public required string Id { get; init; }
    public required string Email { get; init; }
    public string Name { get; init; } = "";
    public string Company { get; init; } = "";
}
public record Ticket(string TicketId, string AttendeeId, string AttendeeName, string AttendeeEmail);

// Fan-out/fan-in
public record EmailResult(string AttendeeId, string Email, bool Success, string? Error);
public record HypeResult(int TotalSent, int Succeeded, EmailResult[] Failed);

// Monitor
public record SalesStats(
    int TotalSold,
    int TotalCapacity,
    int EarlyBirdSold,
    int EarlyBirdCapacity,
    int SalesLastWeek,
    int WeeklyTarget,
    bool EarlyBirdAlertSent,
    bool SoldOutAnnounced)
{
    public int TotalSoldPercent => TotalCapacity == 0 ? 0 : (int)((double)TotalSold / TotalCapacity * 100);
    public int EarlyBirdSoldPercent => EarlyBirdCapacity == 0 ? 0 : (int)((double)EarlyBirdSold / EarlyBirdCapacity * 100);
}

public record SalesCheckResult(
    SalesStats Stats,
    bool EarlyBirdAlertSent,
    bool SoldOutAnnounced,
    bool ExtraMarketingLaunched);
