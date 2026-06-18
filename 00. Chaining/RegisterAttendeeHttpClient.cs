using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._00._Chaining;

public class RegisterAttendeeHttpClient
{
    [Function(nameof(RegisterAttendee))]
    public static async Task<IActionResult> RegisterAttendee(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req,
        [DurableClient] DurableTaskClient client)
    {
        var registration = await req.ReadFromJsonAsync<Registration>();

        var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(RegisterAttendeeOrchestrator),
            registration);

        return new OkObjectResult(new { instanceId });
    }
}
