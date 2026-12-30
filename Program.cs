using RodiumAi.BlazorDemo.Components;
using RodiumAi.BlazorDemo.Services;
using RodiumAi.Sdk;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRodiumAi(o =>
{
    o.ApiKey = builder.Configuration["RODIUMAI_API_KEY"]
               ?? Environment.GetEnvironmentVariable("RODIUMAI_API_KEY");
    o.DefaultModel = builder.Configuration["RODIUMAI_DEFAULT_MODEL"]
                     ?? Environment.GetEnvironmentVariable("RODIUMAI_DEFAULT_MODEL")
                     ?? "openai/gpt-4o";
    o.Timeout = TimeSpan.FromSeconds(60);
    o.StreamTimeout = TimeSpan.FromMinutes(2);
});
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
