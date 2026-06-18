using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._00._Chaining;

public class RegisterAttendeeActivities(ILogger<RegisterAttendeeActivities> log)
{
    [Function(nameof(CreateAttendee))]
    public async Task<Attendee> CreateAttendee([ActivityTrigger] Registration registration)
    {
        log.LogInformation("Creating attendee for {Email}", registration.Email);

        // Simulates a call to an internal system
        await Task.Delay(200);

        return new Attendee
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = registration.Name,
            Email = registration.Email,
            Company = registration.Company,
        };
    }

    [Function(nameof(GenerateTicket))]
    public async Task<Ticket> GenerateTicket([ActivityTrigger] Attendee attendee)
    {
        log.LogInformation("Generating ticket for {Name}", attendee.Name);

        await Task.Delay(150);

        return new Ticket(
            TicketId: $"D&D-{Random.Shared.Next(10000, 99999)}",
            AttendeeId: attendee.Id,
            AttendeeName: attendee.Name,
            AttendeeEmail: attendee.Email);
    }

    [Function(nameof(SendConfirmationEmail))]
    public async Task<Ticket> SendConfirmationEmail([ActivityTrigger] Ticket ticket)
    {
        log.LogInformation(
            "Sending confirmation to {Email} with ticket {TicketId}",
            ticket.AttendeeEmail,
            ticket.TicketId);

        await Task.Delay(150);

        return ticket;
    }
}
