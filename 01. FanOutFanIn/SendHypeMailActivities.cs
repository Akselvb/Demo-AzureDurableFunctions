using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._01._FanOutFanIn;

public class InvalidEmailFormatException(string message) : Exception(message);

public class SendHypeMailActivities(ILogger<SendHypeMailActivities> log)
{
    [Function(nameof(GetAllAttendees))]
    public async Task<Attendee[]> GetAllAttendees([ActivityTrigger] string conferenceId)
    {
        log.LogInformation("Fetching attendees for {ConferenceId}", conferenceId);

        await Task.Delay(100);

        // Demo data
        var names = new[]
        {
            "Odd", "Morten", "Gaute", "Aksel", "Thea",
            "Krister", "Endre", "Max", "Tiril", "Maria",
            "Pål", "William", "Rasmus", "Marie", "Jonas", "Oskar", "Theo",
            "Pål", "Vemund", "Casper", "Mathilde", "Thomas", "Tara", "Tommy",
            "Maria", "Edvard", "Fredrik", "Kristine", "Wisdan", "Jørgen",
            "Karl Ivar", "William", "Tone", "Julie", "Siddise", "Eirik", "Martin"
        };

        return names.Select((name, i) => new Attendee
        {
            Id = $"a{i:D3}",
            Name = name,
            Email = BuildEmail(name, i),
            Company = "Minus 1",
        }).ToArray();
    }

    // A couple of indexes get an @INVALID domain so we have failing emails
    // to demonstrate the human-interaction follow-up flow.
    private static string BuildEmail(string name, int index) =>
        index is 4 or 11
            ? $"{name.ToLower()}@INVALID"
            : $"{name.ToLower()}@email.no";

    [Function(nameof(SendEmail))]
    public async Task<EmailResult> SendEmail([ActivityTrigger] Attendee attendee)
    {
        try
        {
            // Simple format check to demonstrate failures
            if (!attendee.Email.Contains('@') || attendee.Email.EndsWith("@INVALID"))
            {
                throw new InvalidEmailFormatException($"Ugyldig e-postformat: {attendee.Email}");
            }

            // Simulates a call to an email service
            await Task.Delay(80);

            log.LogInformation("Sent hype email to {Email}", attendee.Email);
            return new EmailResult(attendee.Id, attendee.Email, Success: true, Error: null);
        }
        catch (InvalidEmailFormatException ex)
        {
            // We do NOT want to retry on format errors, and NOT fail the orchestrator
            log.LogWarning("Skipped {Email}: {Error}", attendee.Email, ex.Message);
            return new EmailResult(attendee.Id, attendee.Email, Success: false, Error: ex.Message);
        }
    }
}
