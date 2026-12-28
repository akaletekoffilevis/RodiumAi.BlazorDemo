# RodiumAi.BlazorDemo

Blazor Web App (.NET 10) demonstrating the [RodiumAi.Sdk](https://github.com/akaletekoffilevis/RodiumAi.Net.Sdk) package.

## What it does

A single-page chat UI that talks to the RodiumAI gateway:
- **Send** — single chat completion (`Chat.CompleteAsync`).
- **Stream** — SSE streaming (`Chat.CompleteStreamAsync`), tokens rendered as they arrive.

## Architecture (clean, layered)

```
RodiumAi.BlazorDemo
├── Program.cs                 # Composition root: AddRodiumAi (DI)
├── Components/Pages/Chat.razor # UI only — calls RodiumAiClient
└── (no business logic here)
        │
        ▼
RodiumAi.Sdk  (NuGet)         # Public API: resources, client, DI
        │
        ▼
RodiumAi.Infrastructure       # HTTP transport, DTOs, retry, SSE
        │
        ▼
RodiumAi.Application          # Use cases, ports, validation, options
        │
        ▼
RodiumAi.Domain               # Entities, exceptions (no dependencies)
```

The demo only depends on `RodiumAi.Sdk`. All HTTP, retry, SSE parsing and error mapping live inside the SDK — the UI never touches `HttpClient`.

## Configuration

Set the API key (never commit it):

```bash
dotnet user-secrets set RODIUMAI_API_KEY rd_sk_...
```

Or via environment variables: `RODIUMAI_API_KEY`, `RODIUMAI_BASE_URL`, `RODIUMAI_DEFAULT_MODEL`.

## Run

```bash
dotnet watch
```

Then open https://localhost:5001 (or the URL shown).

## Prerequisites
- .NET 10 SDK
- RodiumAI account + API key: https://www.rodiumai.io/dashboard