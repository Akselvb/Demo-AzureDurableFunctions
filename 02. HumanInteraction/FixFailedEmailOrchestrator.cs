using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._02._HumanInteraction;

/// <summary>
/// Pattern 3: Human Interaction.
/// Pauses the orchestration and waits for input from a human,
/// with a timeout so we don't wait forever.
/// </summary>
public static class FixFailedEmailOrchestrator
{
    public const string ApprovalEventName = "EmailCorrected";

    [Function(nameof(FixFailedEmailOrchestrator))]
    public static async Task FixFailedEmail(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var failed = context.GetInput<EmailResult>()
            ?? throw new InvalidOperationException("Mangler EmailResult");

        // Notify the organizer (Slack/Teams/email)
        await context.CallActivityAsync(
            nameof(FixFailedEmailActivities.NotifyOrganizer),
            failed);

        using var cts = new CancellationTokenSource();
        var correctedEmail = context.WaitForExternalEvent<string>(ApprovalEventName);
        var timeout = context.CreateTimer(
            context.CurrentUtcDateTime.AddDays(2),
            cts.Token);

        var winner = await Task.WhenAny(correctedEmail, timeout);

        if (winner == correctedEmail)
        {
            cts.Cancel();
            var newEmail = await correctedEmail;

            var attendee = new Attendee
            {
                Id = failed.AttendeeId,
                Email = newEmail,
            };

            _ = await context.CallActivityAsync<EmailResult>(
                nameof(_01._FanOutFanIn.SendHypeMailActivities.SendEmail),
                attendee);
        }
        else
        {
            await context.CallActivityAsync(
                nameof(FixFailedEmailActivities.MarkAsUnreachable),
                failed.AttendeeId);
        }
    }
}
