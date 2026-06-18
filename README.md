# Azure Durable Functions – Demo

Author: **Aksel**. Made for **Dashi & Dybde, June 3, 2026**.

A demo of the four classic Durable Functions patterns in one cohesive example: organizing a conference.

| # | Pattern | Example |
|---|---------|---------|
| 0 | Function Chaining | Registering an attendee |
| 1 | Fan-out / Fan-in | Sending hype mail to everyone who signed up |
| 2 | Human Interaction | Fixing failed email addresses with human help |
| 3 | Monitor | Tracking ticket sales with a timer-triggered orchestration |

## Run locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local), [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite).

```bash
azurite --silent --location ./azurite-data &
func start
```

Use [Durable Functions Monitor (DFM)](https://github.com/microsoft/DurableFunctionsMonitor) to track instances. Point it at `UseDevelopmentStorage=true`.

## Test the patterns

### 0. Chaining

```bash
curl -X POST http://localhost:7071/api/RegisterAttendee \
  -H "Content-Type: application/json" \
  -d '{"name":"Aksel","email":"aksel@example.no","company":"Minus1"}'
```

### 1. Fan-out / Fan-in

```bash
curl -X POST http://localhost:7071/api/SendHypeMail \
  -H "Content-Type: application/json" \
  -d '"dashi-og-dybde-2027"'
```

### 2. Human Interaction (via composition)

`FixFailedEmail` is not triggered directly — it is a sub-orchestrator of `SendHypeMailWithFollowup`:

```bash
curl -X POST http://localhost:7071/api/SendHypeMailWithFollowup \
  -H "Content-Type: application/json" \
  -d '"dashi-og-dybde-2027"'
```

Find a pending sub-instance in DFM and submit the corrected email:

```bash
curl -X POST "http://localhost:7071/runtime/webhooks/durabletask/instances/{subInstanceId}/raiseEvent/EmailCorrected" \
  -H "Content-Type: application/json" \
  -d '"kari@firma.no"'
```

### 3. Monitor

Runs automatically every hour, on the hour. Manually:

```bash
curl -X POST http://localhost:7071/admin/functions/CheckTicketSales \
  -H "Content-Type: application/json" \
  -d '{"input":""}'
```

## Testing from Rider

Each pattern folder has a `.http` file:

| File | Pattern |
|---|---|
| `00. Chaining/RegisterAttendee.http` | Function Chaining |
| `01. FanOutFanIn/SendHypeMail.http` | Fan-out / Fan-in |
| `02. HumanInteraction/SendHypeMailWithFollowup.http` | Composition + Human Interaction |
| `03. Monitor/CheckTicketSales.http` | Monitor |

Select an environment (`local` or `azure`) via "Run with environment" at the top of the editor. Defined in `http-client.env.json`.

The deployed `azure` environment needs function keys — paste them into a local `http-client.private.env.json` (gitignored):

```json
{
  "azure": {
    "functionMasterKey": "<masterKey>",
    "durableSystemKey": "<systemKey>"
  }
}
```

```bash
az functionapp keys list -g rg-minus1-demos -n func-minus1-demos-df \
  --query "{master:masterKey, durable:systemKeys.durabletask_extension}" -o table
```

## Deploy to Azure

Bicep + scripts live in `Infrastructure/`.

| Resource | Name | Role |
|----------|------|------|
| Resource group | `rg-minus1-demos` | Container |
| Storage account | `stminus1demosdf` | `AzureWebJobsStorage` + Durable Task hub state |
| App Service Plan | `plan-m1-marketdatahub-linux-web-prod` *(reused)* | Existing Linux S1 in another RG |
| Function App #1 | `func-minus1-demos-df` | The demo code (.NET 10 isolated) |
| Function App #2 | `func-minus1-demos-dfm` | Durable Functions Monitor (NuGet `DurableFunctionsMonitor.DotNetIsolated`) |

The names are set at the top of `Infrastructure/deploy.sh`. Storage and Function App names must be globally unique — change them if there's a naming collision.

### Run the deploy

Prerequisites: `az` (logged in), `dotnet` (.NET 10 SDK), `zip`.

```bash
cd Infrastructure
./deploy.sh             # Full deploy
./deploy.sh --code      # Only publish the code (skip Bicep + DFM settings)
```

A full deploy does three things:
1. Bicep deploy
2. Sets DFM app settings (additive — preserves the auth secret)
3. `dotnet publish` + zip deploy of the demo code

`--code` jumps straight to step 3, useful when you're just iterating on the code.

### First-time Easy Auth setup

DFM is protected by App Service Easy Auth, set up manually in the portal (Bicep doesn't touch auth). Do this once after the first `./deploy.sh`:

1. `func-minus1-demos-dfm` → **Settings → Authentication**
2. **Add identity provider** → **Microsoft** → **"Create new app registration"** (Express)
3. **Current tenant - Single tenant**, **Require authentication**, **HTTP 302 redirect**
4. Save

Subsequent deploys don't touch the auth configuration.

> If you see **"Login failed. Failed to load auth config. Request failed with status code 401"** in the DFM UI, the portal setup above is missing.

### Tear down

```bash
./teardown.sh
```

The AAD app registration survives (it lives in Entra ID, not in the RG). After a new deploy you must either repeat the portal setup (Express reuses the app registration), or delete it first:

```bash
az ad app delete --id 19721877-956e-4078-af96-a0a40f05da66
```

## Folder structure

```
Demo-AzureDurableFunctions/
├── Models/                Shared data types
├── 00. Chaining/          Pattern 0 – RegisterAttendee
├── 01. FanOutFanIn/       Pattern 1 – SendHypeMail
├── 02. HumanInteraction/  Pattern 2 – FixFailedEmail
├── 03. Monitor/           Pattern 3 – CheckTicketSales + GetSales
├── Infrastructure/        Bicep + deploy/teardown scripts
├── Program.cs
├── host.json
└── local.settings.json
```
