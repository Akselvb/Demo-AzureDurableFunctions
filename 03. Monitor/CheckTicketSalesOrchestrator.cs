using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._03._Monitor;

/// <summary>
/// The orchestration performs one check and exits.
/// State like "have we sent the early bird alert" lives in business data,
/// not in orchestrator state.
/// </summary>
public static class CheckTicketSalesOrchestrator
{
    [Function(nameof(CheckTicketSalesOrchestrator))]
    public static async Task<SalesCheckResult> CheckTicketSales(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var conferenceId = context.GetInput<string>()
            ?? throw new InvalidOperationException("Mangler conferenceId");

        var logger = context.CreateReplaySafeLogger(nameof(CheckTicketSales));

        var stats = await context.CallActivityAsync<SalesStats>(
            nameof(CheckTicketSalesActivities.GetTicketSales),
            conferenceId);

        var earlyBirdAlertSent = false;
        if (stats is { EarlyBirdSoldPercent: >= 80, EarlyBirdAlertSent: false })
        {
            await context.CallActivityAsync(
                nameof(CheckTicketSalesActivities.SendEarlyBirdAlmostGoneEmail),
                conferenceId);
            await context.CallActivityAsync(
                nameof(CheckTicketSalesActivities.MarkEarlyBirdAlertSent),
                conferenceId);
            earlyBirdAlertSent = true;
        }

        var soldOutAnnounced = false;
        if (stats is { TotalSoldPercent: >= 100, SoldOutAnnounced: false })
        {
            await context.CallActivityAsync(
                nameof(CheckTicketSalesActivities.AnnounceSoldOut),
                conferenceId);
            await context.CallActivityAsync(
                nameof(CheckTicketSalesActivities.MarkSoldOutAnnounced),
                conferenceId);
            soldOutAnnounced = true;
        }

        var extraMarketingLaunched = false;
        if (stats.SalesLastWeek < stats.WeeklyTarget)
        {
            logger.LogWarning(
                "Sales are lagging ({Last} < {Target}), launching extra marketing",
                stats.SalesLastWeek,
                stats.WeeklyTarget);

            await context.CallActivityAsync(
                nameof(CheckTicketSalesActivities.LaunchExtraMarketingCampaign),
                conferenceId);
            extraMarketingLaunched = true;
        }

        return new SalesCheckResult(stats, earlyBirdAlertSent, soldOutAnnounced, extraMarketingLaunched);
    }
}
