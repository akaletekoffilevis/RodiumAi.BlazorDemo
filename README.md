# RodiumAI Demo

A local-first daily chat workspace built with **Blazor Web App (.NET 10)** and the [RodiumAi.Sdk](https://github.com/akaletekoffilevis/RodiumAi.Net.Sdk) NuGet package.

## Features

- **Streaming chat** — SSE responses (`Chat.CompleteStreamAsync`) rendered token by token, with **Stop**, **Regenerate**, and **Edit & resend**.
- **Markdown** — rendered with Markdig (safe HTML disabled, unsafe links stripped), fenced code blocks with a copy button.
- **Local-first storage** — settings, conversations, and theme are stored only in your browser's `localStorage`. No database, no server-side chat history.
- **Settings UI** — API key, base URL, default model, temperature, max tokens, system prompt, and per-conversation overrides.
- **Model discovery** — loads available models from `GET /v1/models` once an API key is set, with a refresh button.
- **Conversation management** — search, rename, delete, new chat, and a responsive sidebar/drawer on mobile.
- **Appearance** — light and dark themes, persisted across reloads.
- **Data portability** — export the current conversation as Markdown (`.md`), export all conversations as JSON, and import conversations from JSON.
- **Accessible dialogs** — focus trap, focus restore, `Escape` to close, `role="dialog"`.

## Configuration

> **Important:** the RodiumAI API key is **not required on the server** and is **not mandatory at deployment**. You enter it directly on the site in **Settings** (gear icon) after deployment.

**No server-side API key or environment variable is required.** Open **Settings** (gear icon) in the app and enter your RodiumAI API key; it is saved in this browser's `localStorage` and sent only to the configured Base URL (`https://api.rodiumai.io/v1` by default).

For local development only, `RODIUMAI_API_KEY` is also accepted as a fallback if no key is entered in Settings. The SDK requires an HTTPS Base URL (`http://localhost` is allowed for local testing against a mock gateway).

The API key is never written to source control, logs, or the server. Use a browser profile you control, and never paste your key into chat messages.

## Run locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download) and a RodiumAI API key from https://www.rodiumai.io/dashboard.

```bash
dotnet run
```

Open the URL shown (e.g. `http://localhost:5187`), open **Settings**, add your API key, and refresh models.

## Deploy to ASP.NET / IIS

1. Install the [.NET 10 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/10.0) on the server.
2. Publish the app: `dotnet publish -c Release -o ./publish`.
3. Point the IIS site/application pool to the published folder (No Managed Code for the app pool).
4. **No `RODIUMAI_API_KEY` environment variable is needed.** The app starts without a server-side key and prompts you to add one in Settings.
5. Open the deployed site and enter your API key in **Settings**.
6. Ensure WebSockets are enabled on IIS for Blazor Server interactive rendering.

> If the host previously failed at startup with `La cle API RodiumAI est requise`, it was caused by a server-side `AddRodiumAi(...)` registration that validated the key on boot. That registration has been removed: this app creates a `RodiumAiClient` per request using the key stored in the browser.

## Tests

```bash
dotnet test tests/RodiumAi.BlazorDemo.Tests/RodiumAi.BlazorDemo.Tests.csproj
```

## Project layout

```
Program.cs                         # Composition root (no server-side API key requirement)
Components/Pages/Chat.razor        # App shell, state-change wiring, theme
Components/Chat/                   # Sidebar, ChatHeader, MessageList, ChatComposer, SettingsDialog
Components/Shared/AppIcon.razor    # Inline SVG icons
Services/ChatState.cs              # Scoped state, localStorage persistence, streaming, export/import
Services/MarkdownRenderer.cs       # Markdig safe Markdown pipeline
Models/ChatModels.cs               # Settings, conversations, messages, export envelope
wwwroot/app.css, wwwroot/chat.js   # Design system, dark theme, JS interop helpers
tests/RodiumAi.BlazorDemo.Tests/   # xUnit tests for ChatState and MarkdownRenderer
```
