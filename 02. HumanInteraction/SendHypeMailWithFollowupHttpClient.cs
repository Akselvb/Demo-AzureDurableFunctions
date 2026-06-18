using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace Minus1.Demos.AzureDurableFunctions._02._HumanInteraction;

public class SendHypeMailWithFollowupHttpClient
{
    [Function(nameof(SendHypeMailWithFollowup))]
    public static async Task<IActionResult> SendHypeMailWithFollowup(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req,
        [DurableClient] DurableTaskClient client)
    {
        var conferenceId = await req.ReadFromJsonAsync<string>();

        var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(SendHypeMailWithFollowupOrchestrator),
            conferenceId);

        return new OkObjectResult(new { instanceId });
    }
}
