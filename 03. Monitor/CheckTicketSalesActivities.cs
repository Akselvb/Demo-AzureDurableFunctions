using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._03._Monitor;

public class CheckTicketSalesActivities(ILogger<CheckTicketSalesActivities> log)
{
    [Function(nameof(GetTicketSales))]
    public async Task<SalesStats> GetTicketSales([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Fetching sales status for {ConferenceId}", conferenceId);

        await Task.Delay(120);

        // Simulated data – in reality this would come from a ticketing system/CRM
        return new SalesStats(
            TotalSold: Random.Shared.Next(2000, 3001),
            TotalCapacity: 3000,
            EarlyBirdSold: Random.Shared.Next(150, 251),
            EarlyBirdCapacity: 250,
            SalesLastWeek: Random.Shared.Next(50, 200),
            WeeklyTarget: 100,
            EarlyBirdAlertSent: false,
            SoldOutAnnounced: false);
    }

    [Function(nameof(SendEarlyBirdAlmostGoneEmail))]
    public async Task SendEarlyBirdAlmostGoneEmail([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Sending 'early bird almost gone' email for {ConferenceId}", conferenceId);
        await Task.Delay(80);
    }

    [Function(nameof(MarkEarlyBirdAlertSent))]
    public async Task MarkEarlyBirdAlertSent([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Marking early bird alert as sent for {ConferenceId}", conferenceId);
        await Task.Delay(50);
    }

    [Function(nameof(AnnounceSoldOut))]
    public async Task AnnounceSoldOut([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Announcing sold out for {ConferenceId}", conferenceId);
        await Task.Delay(80);
    }

    [Function(nameof(MarkSoldOutAnnounced))]
    public async Task MarkSoldOutAnnounced([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Marking sold-out announcement for {ConferenceId}", conferenceId);
        await Task.Delay(50);
    }

    [Function(nameof(LaunchExtraMarketingCampaign))]
    public async Task LaunchExtraMarketingCampaign([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Starting extra marketing campaign for {ConferenceId}", conferenceId);
        await Task.Delay(150);
    }
}
