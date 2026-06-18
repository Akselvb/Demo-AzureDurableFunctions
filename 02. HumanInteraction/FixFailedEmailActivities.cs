using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._02._HumanInteraction;

public class FixFailedEmailActivities(ILogger<FixFailedEmailActivities> log)
{
    [Function(nameof(NotifyOrganizer))]
    public async Task NotifyOrganizer([ActivityTrigger] EmailResult failed)
    {
        log.LogInformation(
            "Notifying organizer about failure for {AttendeeId} ({Email}): {Error}",
            failed.AttendeeId,
            failed.Email,
            failed.Error);

        // Here we would send a Slack/Teams message with a link to an internal tool.
        // In the tool, the organizer can enter the correct email, which is then called back
        // via the raiseEvent endpoint with an EmailCorrected event.
        await Task.Delay(80);
    }

    [Function(nameof(MarkAsUnreachable))]
    public async Task MarkAsUnreachable([ActivityTrigger] string attendeeId)
    {
        log.LogWarning("Marking {AttendeeId} as unreachable", attendeeId);
        await Task.Delay(50);
    }
}
