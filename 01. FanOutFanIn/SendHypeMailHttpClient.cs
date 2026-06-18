using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace Minus1.Demos.AzureDurableFunctions._01._FanOutFanIn;

public class SendHypeMailHttpClient
{
    [Function(nameof(SendHypeMail))]
    public static async Task<IActionResult> SendHypeMail(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req,
        [DurableClient] DurableTaskClient client)
    {
        var conferenceId = await req.ReadFromJsonAsync<string>();

        var instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(SendHypeMailOrchestrator),
            conferenceId);

        return new OkObjectResult(new { instanceId });
    }
}
