using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._00._Chaining;

/// <summary>
/// Pattern 1: Function Chaining.
/// Output from one step becomes input to the next. Linear dependency.
/// </summary>
public static class RegisterAttendeeOrchestrator
{
    [Function(nameof(RegisterAttendeeOrchestrator))]
    public static async Task<Ticket> RegisterAttendee(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var registration = context.GetInput<Registration>()
            ?? throw new InvalidOperationException("Registration input mangler");

        // Step 1: create the attendee
        var attendee = await context.CallActivityAsync<Attendee>(
            nameof(RegisterAttendeeActivities.CreateAttendee),
            registration);

        // Step 2: generate ticket (depends on attendee)
        var ticket = await context.CallActivityAsync<Ticket>(
            nameof(RegisterAttendeeActivities.GenerateTicket),
            attendee);

        // Step 3: send confirmation (depends on ticket)
        var confirmedTicket = await context.CallActivityAsync<Ticket>(
            nameof(RegisterAttendeeActivities.SendConfirmationEmail),
            ticket);

        return confirmedTicket;
    }
}
