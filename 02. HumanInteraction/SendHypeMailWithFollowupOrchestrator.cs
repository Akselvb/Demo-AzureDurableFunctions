using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Minus1.Demos.AzureDurableFunctions._01._FanOutFanIn;
using Minus1.Demos.AzureDurableFunctions.Models;

namespace Minus1.Demos.AzureDurableFunctions._02._HumanInteraction;

/// <summary>
/// Bonus: shows how patterns are combined.
/// First fan-out/fan-in, then one human-interaction sub-orchestrator per failed email.
/// </summary>
public static class SendHypeMailWithFollowupOrchestrator
{
    [Function(nameof(SendHypeMailWithFollowupOrchestrator))]
    public static async Task<HypeResult> SendHypeMailWithFollowup(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var conferenceId = context.GetInput<string>()
            ?? throw new InvalidOperationException("Mangler conferenceId");

        // Step 1: run the entire fan-out/fan-in orchestration as a sub-orchestrator
        var result = await context.CallSubOrchestratorAsync<HypeResult>(
            nameof(SendHypeMailOrchestrator),
            conferenceId);

        // Step 2: fan-out again – one human-interaction orchestrator per failed email
        var fixTasks = result.Failed
            .Select(f => context.CallSubOrchestratorAsync(
                nameof(FixFailedEmailOrchestrator),
                f))
            .ToList();

        await Task.WhenAll(fixTasks);

        return result;
    }
}
