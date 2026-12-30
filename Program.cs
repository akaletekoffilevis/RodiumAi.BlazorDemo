using RodiumAi.BlazorDemo.Components;
using RodiumAi.BlazorDemo.Services;

var builder = WebApplication.CreateBuilder(args);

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
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
