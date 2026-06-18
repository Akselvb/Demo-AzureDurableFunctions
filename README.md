# Azure Durable Functions – Demo

Forfatter: **Aksel**. Laget til **Dashi & Dybde 03.06.2027**.

Demo av de fire klassiske Durable Functions-mønstrene i ett sammenhengende eksempel: arrangering av en konferanse.

| # | Mønster | Eksempel |
|---|---------|----------|
| 0 | Function Chaining | Registrere en deltaker |
| 1 | Fan-out / Fan-in | Sende hype-mail til alle påmeldte |
| 2 | Human Interaction | Fikse feilede e-postadresser med menneskehjelp |
| 3 | Monitor | Følge billettsalget med timer-trigget orkestrering |

## Kjør lokalt

Forutsetninger: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local), [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite).

```bash
azurite --silent --location ./azurite-data &
cd Minus1.Demos/AzureDurableFunctions
func start
```

Bruk [Durable Functions Monitor (DFM)](https://github.com/microsoft/DurableFunctionsMonitor) for å følge instanser. Pek den mot `UseDevelopmentStorage=true`.

## Test mønstrene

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

### 2. Human Interaction (via komposisjon)

`FixFailedEmail` trigges ikke direkte — det er en sub-orchestrator av `SendHypeMailWithFollowup`:

```bash
curl -X POST http://localhost:7071/api/SendHypeMailWithFollowup \
  -H "Content-Type: application/json" \
  -d '"dashi-og-dybde-2027"'
```

Finn en ventende sub-instans i DFM og send inn korrigert e-post:

```bash
curl -X POST "http://localhost:7071/runtime/webhooks/durabletask/instances/{subInstanceId}/raiseEvent/EmailCorrected" \
  -H "Content-Type: application/json" \
  -d '"kari@firma.no"'
```

### 3. Monitor

Kjører hver hele time automatisk. Manuelt:

```bash
curl -X POST http://localhost:7071/admin/functions/CheckTicketSales \
  -H "Content-Type: application/json" \
  -d '{"input":""}'
```

## Teste fra Rider

Hver mønstermappe har en `.http`-fil:

| Fil | Mønster |
|---|---|
| `00. Chaining/RegisterAttendee.http` | Function Chaining |
| `01. FanOutFanIn/SendHypeMail.http` | Fan-out / Fan-in |
| `02. HumanInteraction/SendHypeMailWithFollowup.http` | Komposisjon + Human Interaction |
| `03. Monitor/CheckTicketSales.http` | Monitor |

Velg miljø (`local` eller `azure`) via "Run with environment" øverst i editor-en. Definert i `http-client.env.json`.

For deployed `azure`-miljø trengs function keys — lim dem inn i en lokal `http-client.private.env.json` (gitignored):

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

## Deploy til Azure

Bicep + scripts ligger i `Infrastructure/`.

| Ressurs | Navn | Rolle |
|---------|------|-------|
| Resource group | `rg-minus1-demos` | Container |
| Storage account | `stminus1demosdf` | `AzureWebJobsStorage` + Durable Task hub-state |
| App Service Plan | `plan-m1-marketdatahub-linux-web-prod` *(reused)* | Eksisterende Linux S1 i annen RG |
| Function App #1 | `func-minus1-demos-df` | Demo-koden (.NET 10 isolated) |
| Function App #2 | `func-minus1-demos-dfm` | Durable Functions Monitor (NuGet `DurableFunctionsMonitor.DotNetIsolated`) |

Navnene settes øverst i `Infrastructure/deploy.sh`. Storage- og Function App-navn må være globalt unike — endre dem ved navnekollisjon.

### Kjør deploy

Forutsetninger: `az` (logget inn), `dotnet` (.NET 10 SDK), `zip`.

```bash
cd Minus1.Demos/AzureDurableFunctions/Infrastructure
./deploy.sh             # Full deploy
./deploy.sh --code      # Bare publiser koden (skipp Bicep + DFM-settings)
```

Full deploy gjør tre ting:
1. Bicep-deploy
2. Setter DFM app settings (additivt — bevarer auth-secret-en)
3. `dotnet publish` + zip-deploy av demo-koden

`--code` hopper rett til steg 3, nyttig når du bare itererer på koden.

### Førstegangs-oppsett av Easy Auth

DFM er beskyttet av App Service Easy Auth, satt opp manuelt i portalen (Bicep rører ikke auth). Gjør én gang etter første `./deploy.sh`:

1. `func-minus1-demos-dfm` → **Settings → Authentication**
2. **Add identity provider** → **Microsoft** → **"Create new app registration"** (Express)
3. **Current tenant - Single tenant**, **Require authentication**, **HTTP 302 redirect**
4. Save

Påfølgende deploys rører ikke auth-konfigurasjonen.

> Ser du **"Login failed. Failed to load auth config. Request failed with status code 401"** i DFM-UI-en, mangler portal-oppsettet over.

### Rive ned

```bash
./teardown.sh
```

AAD-app-registreringen overlever (lever i Entra ID, ikke i RG-en). Etter ny deploy må du enten gjenta portal-oppsettet (Express gjenbruker app reg-en), eller slette den først:

```bash
az ad app delete --id 19721877-956e-4078-af96-a0a40f05da66
```

## Mappestruktur

```
AzureDurableFunctions/
├── Models/                Felles datatyper
├── 00. Chaining/          Mønster 0 – RegisterAttendee
├── 01. FanOutFanIn/       Mønster 1 – SendHypeMail
├── 02. HumanInteraction/  Mønster 2 – FixFailedEmail
├── 03. Monitor/           Mønster 3 – CheckTicketSales + GetSales
├── Infrastructure/        Bicep + deploy/teardown-scripts
├── Program.cs
├── host.json
└── local.settings.json
```
