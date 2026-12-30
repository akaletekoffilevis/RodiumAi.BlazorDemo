using Microsoft.AspNetCore.HttpOverrides;
using RodiumAi.BlazorDemo.Components;
using RodiumAi.BlazorDemo.Services;

var builder = WebApplication.CreateBuilder(args);

// Honor X-Forwarded-* headers so the app works behind a TLS-terminating
// reverse proxy (shared hosting / IIS / flyasp): correct scheme/host for
// redirects and Blazor's SignalR negotiation.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// No server-side AddRodiumAi registration: the API key lives in the browser
// (localStorage) and ChatState builds RodiumAiClient per request with it.
// Registering AddRodiumAi would require a server key at startup and prevent
// deployment to hosts that do not configure RODIUMAI_API_KEY.
builder.Services.AddScoped<ChatState>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseForwardedHeaders();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseWebSockets();
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
