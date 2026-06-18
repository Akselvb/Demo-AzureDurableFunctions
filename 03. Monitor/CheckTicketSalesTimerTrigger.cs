using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;

namespace Minus1.Demos.AzureDurableFunctions._03._Monitor;

/// <summary>
/// Pattern 4: Monitor.
/// A plain timer-triggered Function that starts a new orchestration every hour.
/// </summary>
public class CheckTicketSalesTimerTrigger
{
    [Function(nameof(CheckTicketSales))]
    public async Task CheckTicketSales(
        // Cron: every hour on the hour.
        [TimerTrigger("0 0 * * * *")] TimerInfo timer,
        [DurableClient] DurableTaskClient client)
    {
        const string conferenceId = "dashi-og-dybde-2027";

        _ = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(CheckTicketSalesOrchestrator),
            conferenceId);
    }
}
