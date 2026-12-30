using System.Text.Json;
using Microsoft.JSInterop;
using RodiumAi.BlazorDemo.Models;
using RodiumAi.BlazorDemo.Services;
using Xunit;

namespace RodiumAi.BlazorDemo.Tests;

public sealed class ChatStateTests
{
    [Fact]
    public async Task InitializeLoadsSettingsConversationsAndTheme()
    {
        var js = new FakeJSRuntime();
        js.Store[ChatState.SettingsKey] = JsonSerializer.Serialize(new ChatSettings { ApiKey = "rd_sk_test", DefaultModel = "m1" }, ChatState.JsonOptions);
        js.Store[ChatState.ConversationsKey] = JsonSerializer.Serialize(new List<Conversation>
        {
            new() { Title = "Saved chat", Messages = { new ChatMessageEntry { Role = "user", Content = "hi" } } }
        }, ChatState.JsonOptions);
        js.Store[ChatState.ThemeKey] = "dark";

        var state = new ChatState(js);
        await state.InitializeAsync();

        Assert.Equal("rd_sk_test", state.Settings.ApiKey);
        Assert.Equal("m1", state.Settings.DefaultModel);
        Assert.Single(state.Conversations);
        Assert.Equal("Saved chat", state.Current!.Title);
        Assert.Equal("dark", state.Theme);
    }

    [Fact]
    public async Task PersistsSettingsAndConversationChanges()
    {
        var js = new FakeJSRuntime();
        var state = new ChatState(js);
        await state.InitializeAsync();

        await state.SaveSettingsAsync(new ChatSettings { ApiKey = "rd_sk_1", BaseUrl = "https://localhost/v1", DefaultModel = "m2" });
        state.SetTheme("dark");
        state.RenameConversation(state.CurrentConversationId!, "Renamed");
        await state.PersistAsync();

        var settings = JsonSerializer.Deserialize<ChatSettings>(js.Store[ChatState.SettingsKey]!, ChatState.JsonOptions);
        var conversations = JsonSerializer.Deserialize<List<Conversation>>(js.Store[ChatState.ConversationsKey]!, ChatState.JsonOptions);

        Assert.Equal("rd_sk_1", settings!.ApiKey);
        Assert.Equal("m2", settings.DefaultModel);
        Assert.Equal("dark", js.Store[ChatState.ThemeKey]);
        Assert.Equal("Renamed", conversations![0].Title);
    }

    [Fact]
    public async Task ExportAndImportRoundTripWithoutDuplicateIds()
    {
        var js = new FakeJSRuntime();
        var state = new ChatState(js);
        await state.InitializeAsync();
        state.Current!.Messages.Add(new ChatMessageEntry { Role = "user", Content = "Hello" });
        state.Current.Messages.Add(new ChatMessageEntry { Role = "assistant", Content = "**Hi**" });

        var md = state.ExportCurrentAsMarkdown();
        Assert.Contains("# New chat", md);
        Assert.Contains("Hello", md);
        Assert.Contains("**Hi**", md);

        var json = state.ExportAllAsJson();
        var added = state.ImportFromJson(json);

        Assert.Equal(1, added);
        Assert.Equal(2, state.Conversations.Count);
        Assert.NotEqual(state.Conversations[0].Id, state.Conversations[1].Id);
    }

    [Fact]
    public void ImportRejectsInvalidJson()
    {
        var state = new ChatState(new FakeJSRuntime());
        Assert.Throws<InvalidDataException>(() => state.ImportFromJson("not json"));
        Assert.Throws<InvalidDataException>(() => state.ImportFromJson("[]"));
    }

    [Fact]
    public async Task WithoutApiKeyLoadModelsClearsModelsAndSetsStatus()
    {
        var state = new ChatState(new FakeJSRuntime());
        await state.InitializeAsync();
        await state.LoadModelsAsync();

        Assert.Empty(state.Models);
        Assert.Contains("API key", state.StatusMessage);
    }

    [Fact]
    public async Task ConversationOverridesTakePrecedenceOverGlobalSettings()
    {
        var js = new FakeJSRuntime();
        var state = new ChatState(js);
        await state.InitializeAsync();
        await state.SaveSettingsAsync(new ChatSettings { DefaultModel = "global-model", Temperature = 0.5, SystemPrompt = "global" });

        Assert.Equal("global-model", state.EffectiveModel);
        Assert.Equal(0.5, state.EffectiveTemperature);

        state.UpdateConversationSettings(new Conversation { Model = "chat-model", Temperature = 1.2, MaxTokens = 512, SystemPrompt = "chat" });

        Assert.Equal("chat-model", state.EffectiveModel);
        Assert.Equal(1.2, state.EffectiveTemperature);
        Assert.Equal(512, state.EffectiveMaxTokens);
        Assert.Equal("chat", state.EffectiveSystemPrompt);

        state.ResetConversationSettings();
        Assert.Equal("global-model", state.EffectiveModel);
        Assert.Equal(0.5, state.EffectiveTemperature);
        Assert.Equal("global", state.EffectiveSystemPrompt);
    }

    private sealed class FakeJSRuntime : IJSRuntime
    {
        public Dictionary<string, string?> Store { get; } = new();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            object? result = null;
            if (identifier == "chatStore.get")
                result = Store.TryGetValue((string)args![0]!, out var value) ? value : null;
            else if (identifier == "chatStore.set")
                Store[(string)args![0]!] = args[1]?.ToString();
            return ValueTask.FromResult((TValue)result!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }
}
