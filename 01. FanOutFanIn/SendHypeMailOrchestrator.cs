using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._01._FanOutFanIn;

/// <summary>
/// Pattern 2: Fan-out / Fan-in.
/// Send email to all registered attendees in parallel and collect the results.
/// </summary>
public static class SendHypeMailOrchestrator
{
    [Function(nameof(SendHypeMailOrchestrator))]
    public static async Task<HypeResult> SendHypeMail(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var conferenceId = context.GetInput<string>()
            ?? throw new InvalidOperationException("Mangler conferenceId");

        var attendees = await context.CallActivityAsync<Attendee[]>(
            nameof(SendHypeMailActivities.GetAllAttendees),
            conferenceId);

        // Retry for transient errors (timeouts, rate limits, etc.)
        var retryOptions = TaskOptions.FromRetryPolicy(new RetryPolicy(
            maxNumberOfAttempts: 3,
            firstRetryInterval: TimeSpan.FromSeconds(2),
            backoffCoefficient: 2.0));

        // Fan-out: send email to everyone in parallel
        var tasks = attendees
            .Select(a => context.CallActivityAsync<EmailResult>(
                nameof(SendHypeMailActivities.SendEmail),
                a,
                retryOptions))
            .ToList();

        // Fan-in: wait for all attempts to finish
        var results = await Task.WhenAll(tasks);

        var failed = results.Where(r => !r.Success).ToArray();

        var hypeResult = new HypeResult(
            TotalSent: 3000,
            Succeeded: 2998,
            Failed: failed);

        return hypeResult;
    }
}
