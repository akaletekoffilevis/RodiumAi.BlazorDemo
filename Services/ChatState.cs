using System.Text;
using System.Text.Json;
using Microsoft.JSInterop;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Sdk;
using RodiumAi.BlazorDemo.Models;

namespace RodiumAi.BlazorDemo.Services;

public sealed class ChatState(IJSRuntime js)
{
    public const string SettingsKey = "rodiumai.settings";
    public const string ConversationsKey = "rodiumai.conversations";
    public const string ThemeKey = "rodiumai.theme";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly object _gate = new();
    private bool _loaded;
    private CancellationTokenSource? _cts;

    public ChatSettings Settings { get; private set; } = new();
    public List<Conversation> Conversations { get; private set; } = new();
    public string? CurrentConversationId { get; private set; }
    public IReadOnlyList<ModelInfo> Models { get; private set; } = Array.Empty<ModelInfo>();
    public bool IsStreaming { get; private set; }
    public string StreamingContent { get; private set; } = "";
    public string? StatusMessage { get; private set; }
    public bool IsLoadingModels { get; private set; }
    public string Theme { get; private set; } = "light";

    public event Action? OnChange;

    public Conversation? Current => Conversations.FirstOrDefault(c => c.Id == CurrentConversationId);
    public IReadOnlyList<ChatMessageEntry> Messages => Current?.Messages ?? (IReadOnlyList<ChatMessageEntry>)Array.Empty<ChatMessageEntry>();

    public string EffectiveApiKey => !string.IsNullOrWhiteSpace(Settings.ApiKey)
        ? Settings.ApiKey.Trim()
        : (Environment.GetEnvironmentVariable("RODIUMAI_API_KEY") ?? "");

    public string EffectiveBaseUrl => !string.IsNullOrWhiteSpace(Settings.BaseUrl)
        ? Settings.BaseUrl.Trim()
        : "https://api.rodiumai.io/v1";

    public bool HasApiKey => !string.IsNullOrWhiteSpace(EffectiveApiKey);

    public string EffectiveModel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Current?.Model)) return Current!.Model!;
            if (!string.IsNullOrWhiteSpace(Settings.DefaultModel)) return Settings.DefaultModel;
            return Models.Count > 0 ? Models[0].Id : "openai/gpt-4o";
        }
    }

    public string? EffectiveSystemPrompt =>
        !string.IsNullOrWhiteSpace(Current?.SystemPrompt) ? Current!.SystemPrompt :
        !string.IsNullOrWhiteSpace(Settings.SystemPrompt) ? Settings.SystemPrompt.Trim() : null;

    public double? EffectiveTemperature => Current?.Temperature ?? Settings.Temperature;
    public int? EffectiveMaxTokens => Current?.MaxTokens ?? Settings.MaxTokens;

    public async Task InitializeAsync()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            var settingsJson = await js.InvokeAsync<string?>("chatStore.get", SettingsKey);
            if (!string.IsNullOrWhiteSpace(settingsJson))
                Settings = JsonSerializer.Deserialize<ChatSettings>(settingsJson, JsonOptions) ?? new ChatSettings();

            var convJson = await js.InvokeAsync<string?>("chatStore.get", ConversationsKey);
            if (!string.IsNullOrWhiteSpace(convJson))
                Conversations = JsonSerializer.Deserialize<List<Conversation>>(convJson, JsonOptions) ?? new List<Conversation>();

            var theme = await js.InvokeAsync<string?>("chatStore.get", ThemeKey);
            Theme = theme == "dark" ? "dark" : "light";
        }
        catch
        {
            Settings = new ChatSettings();
            Conversations = new List<Conversation>();
            Theme = "light";
        }

        EnsureAtLeastOneConversation();
        CurrentConversationId ??= Conversations.OrderByDescending(c => c.UpdatedAt).First().Id;
        Notify();
    }

    public async Task PersistAsync()
    {
        try
        {
            await js.InvokeVoidAsync("chatStore.set", SettingsKey, JsonSerializer.Serialize(Settings, JsonOptions));
            await js.InvokeVoidAsync("chatStore.set", ConversationsKey, JsonSerializer.Serialize(Conversations, JsonOptions));
            await js.InvokeVoidAsync("chatStore.set", ThemeKey, Theme);
        }
        catch
        {
            // ignore localStorage failures
        }
    }

    public void SetTheme(string theme)
    {
        Theme = theme == "dark" ? "dark" : "light";
        _ = PersistAsync();
        Notify();
    }

    public void ToggleTheme() => SetTheme(Theme == "dark" ? "light" : "dark");

    public void NewConversation()
    {
        var conv = new Conversation { Title = "New chat" };
        Conversations.Insert(0, conv);
        CurrentConversationId = conv.Id;
        StatusMessage = null;
        Notify();
    }

    public void SelectConversation(string id)
    {
        if (Conversations.Any(c => c.Id == id))
        {
            CurrentConversationId = id;
            StatusMessage = null;
            Notify();
        }
    }

    public void RenameConversation(string id, string title)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == id);
        if (conv is null) return;
        var trimmed = (title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) return;
        conv.Title = trimmed;
        conv.UpdatedAt = DateTime.UtcNow;
        Notify();
    }

    public void DeleteConversation(string id)
    {
        var conv = Conversations.FirstOrDefault(c => c.Id == id);
        if (conv is null) return;
        Conversations.Remove(conv);
        EnsureAtLeastOneConversation();
        if (CurrentConversationId == id)
            CurrentConversationId = Conversations.OrderByDescending(c => c.UpdatedAt).First().Id;
        Notify();
    }

    public async Task SaveSettingsAsync(ChatSettings settings)
    {
        Settings = new ChatSettings
        {
            ApiKey = settings.ApiKey?.Trim() ?? "",
            BaseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? "https://api.rodiumai.io/v1" : settings.BaseUrl.Trim(),
            DefaultModel = settings.DefaultModel?.Trim() ?? "",
            Temperature = settings.Temperature,
            MaxTokens = settings.MaxTokens,
            SystemPrompt = settings.SystemPrompt ?? ""
        };
        await PersistAsync();
        Notify();
        await LoadModelsAsync();
    }

    public void UpdateConversationSettings(Conversation values)
    {
        var conv = EnsureCurrent();
        conv.Model = string.IsNullOrWhiteSpace(values.Model) ? null : values.Model.Trim();
        conv.Temperature = values.Temperature;
        conv.MaxTokens = values.MaxTokens;
        conv.SystemPrompt = string.IsNullOrWhiteSpace(values.SystemPrompt) ? null : values.SystemPrompt.Trim();
        conv.UpdatedAt = DateTime.UtcNow;
        Notify();
    }

    public void ResetConversationSettings()
    {
        var conv = Current;
        if (conv is null) return;
        conv.Model = null;
        conv.Temperature = null;
        conv.MaxTokens = null;
        conv.SystemPrompt = null;
        conv.UpdatedAt = DateTime.UtcNow;
        Notify();
    }

    public void SetConversationModel(string model)
    {
        var conv = Current;
        if (conv is null) return;
        conv.Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        Notify();
    }

    public async Task LoadModelsAsync()
    {
        if (!HasApiKey)
        {
            Models = Array.Empty<ModelInfo>();
            StatusMessage = "Add an API key in Settings to load models and chat.";
            Notify();
            return;
        }

        IsLoadingModels = true;
        Notify();
        try
        {
            using var client = BuildClient();
            var list = await client.Models.ListAsync();
            Models = list?.ToList() ?? new List<ModelInfo>();
            if (Models.Count > 0 && string.IsNullOrWhiteSpace(Settings.DefaultModel))
            {
                Settings.DefaultModel = Models[0].Id;
                await PersistAsync();
            }
            if (string.IsNullOrWhiteSpace(StatusMessage) || StatusMessage.Contains("API key", StringComparison.OrdinalIgnoreCase))
                StatusMessage = null;
        }
        catch (Exception ex)
        {
            Models = Array.Empty<ModelInfo>();
            StatusMessage = $"Could not load models: {ex.Message}";
        }
        finally
        {
            IsLoadingModels = false;
            Notify();
        }
    }

    public async Task SendAsync(string userText)
    {
        var text = (userText ?? "").Trim();
        if (string.IsNullOrWhiteSpace(text) || IsStreaming) return;
        if (!HasApiKey)
        {
            StatusMessage = "No API key configured. Open Settings to add your RodiumAI API key.";
            Notify();
            return;
        }

        var conv = EnsureCurrent();
        conv.Messages.Add(new ChatMessageEntry { Role = "user", Content = text });
        if (conv.Title == "New chat")
            conv.Title = MakeTitle(text);
        conv.UpdatedAt = DateTime.UtcNow;

        await StreamAssistantAsync(conv);
    }

    public async Task RegenerateLastAsync()
    {
        if (IsStreaming) return;
        var conv = Current;
        if (conv is null) return;
        var lastAssistantIndex = conv.Messages.FindLastIndex(m => m.Role == "assistant");
        if (lastAssistantIndex < 0) return;
        conv.Messages.RemoveAt(lastAssistantIndex);
        conv.UpdatedAt = DateTime.UtcNow;
        Notify();
        await StreamAssistantAsync(conv);
    }

    public async Task EditLastUserAndSendAsync(string newText)
    {
        if (IsStreaming) return;
        var conv = Current;
        if (conv is null) return;
        var lastUserIndex = conv.Messages.FindLastIndex(m => m.Role == "user");
        if (lastUserIndex < 0) return;
        var text = (newText ?? "").Trim();
        if (string.IsNullOrWhiteSpace(text)) return;

        conv.Messages = conv.Messages.Take(lastUserIndex).ToList();
        conv.Messages.Add(new ChatMessageEntry { Role = "user", Content = text });
        conv.UpdatedAt = DateTime.UtcNow;
        Notify();
        await StreamAssistantAsync(conv);
    }

    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
    }

    public string ExportCurrentAsMarkdown()
    {
        var conv = Current;
        if (conv is null) return "";
        var sb = new StringBuilder();
        sb.Append("# ").Append(conv.Title).AppendLine();
        sb.AppendLine();
        sb.Append("_Model: ").Append(conv.Model ?? Settings.DefaultModel).Append(" · Exported: ")
          .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm")).Append("_").AppendLine();
        sb.AppendLine();
        foreach (var m in conv.Messages)
        {
            sb.Append("## ").Append(m.Role == "user" ? "You" : "RodiumAI").AppendLine();
            sb.AppendLine();
            sb.AppendLine(m.Content);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public string ExportAllAsJson()
    {
        var envelope = new ChatExportEnvelope { Conversations = Conversations };
        return JsonSerializer.Serialize(envelope, JsonOptions);
    }

    public int ImportFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return 0;
        List<Conversation>? incoming;
        try
        {
            var envelope = JsonSerializer.Deserialize<ChatExportEnvelope>(json, JsonOptions);
            incoming = envelope?.Conversations;
            if (incoming is null)
                incoming = JsonSerializer.Deserialize<List<Conversation>>(json, JsonOptions);
        }
        catch (JsonException)
        {
            throw new InvalidDataException("The file is not valid RodiumAI chat JSON.");
        }

        if (incoming is null || incoming.Count == 0)
            throw new InvalidDataException("No conversations found in this file.");

        var existingIds = Conversations.Select(c => c.Id).ToHashSet();
        var added = 0;
        foreach (var c in incoming)
        {
            if (c is null) continue;
            c.Id = string.IsNullOrWhiteSpace(c.Id) || existingIds.Contains(c.Id)
                ? Guid.NewGuid().ToString("N")
                : c.Id;
            existingIds.Add(c.Id);
            c.Messages ??= new List<ChatMessageEntry>();
            if (c.CreatedAt == default) c.CreatedAt = DateTime.UtcNow;
            if (c.UpdatedAt == default) c.UpdatedAt = c.CreatedAt;
            if (string.IsNullOrWhiteSpace(c.Title)) c.Title = "Imported chat";
            Conversations.Add(c);
            added++;
        }

        EnsureAtLeastOneConversation();
        CurrentConversationId = Conversations.OrderByDescending(c => c.UpdatedAt).First().Id;
        Notify();
        return added;
    }

    private async Task StreamAssistantAsync(Conversation conv)
    {
        StatusMessage = null;
        IsStreaming = true;
        StreamingContent = "";
        _cts = new CancellationTokenSource();
        Notify();

        var assistant = new ChatMessageEntry { Role = "assistant", Content = "" };
        conv.Messages.Add(assistant);

        try
        {
            using var client = BuildClient();
            var request = BuildRequest(conv);
            await foreach (var chunk in client.Chat.CompleteStreamAsync(request, _cts.Token))
            {
                if (!string.IsNullOrEmpty(chunk.Content))
                {
                    StreamingContent += chunk.Content;
                    assistant.Content = StreamingContent;
                    Notify();
                }
            }
        }
        catch (OperationCanceledException)
        {
            if (string.IsNullOrWhiteSpace(assistant.Content))
                assistant.Content = "[Generation stopped]";
        }
        catch (Exception ex)
        {
            assistant.IsError = true;
            assistant.Content = string.IsNullOrWhiteSpace(assistant.Content)
                ? $"Error: {ex.Message}"
                : assistant.Content + "\n\n[Error: " + ex.Message + "]";
            StatusMessage = ex.Message;
        }
        finally
        {
            IsStreaming = false;
            _cts?.Dispose();
            _cts = null;
            StreamingContent = "";
            conv.UpdatedAt = DateTime.UtcNow;
            await PersistAsync();
            Notify();
        }
    }

    private ChatCompletionRequest BuildRequest(Conversation conv)
    {
        var msgs = new List<ChatMessage>();
        var systemPrompt = EffectiveSystemPrompt;
        if (!string.IsNullOrWhiteSpace(systemPrompt))
            msgs.Add(ChatMessage.System(systemPrompt!.Trim()));

        foreach (var m in conv.Messages.Where(m => !m.IsError && !(m.Role == "assistant" && string.IsNullOrWhiteSpace(m.Content))))
        {
            if (m.Role == "user") msgs.Add(ChatMessage.User(m.Content));
            else if (m.Role == "assistant") msgs.Add(ChatMessage.Assistant(m.Content));
        }

        if (msgs.Count > 0)
        {
            var last = msgs[^1];
            var roleName = last.Role.ToString();
            if (roleName.Equals("assistant", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(last.Content))
                msgs.RemoveAt(msgs.Count - 1);
        }

        var model = !string.IsNullOrWhiteSpace(conv.Model) ? conv.Model! : EffectiveModel;
        var temperature = EffectiveTemperature;
        var maxTokens = EffectiveMaxTokens;
        if (temperature.HasValue && maxTokens.HasValue)
            return new ChatCompletionRequest(model, msgs) { Temperature = temperature.Value, MaxTokens = maxTokens.Value };
        if (temperature.HasValue)
            return new ChatCompletionRequest(model, msgs) { Temperature = temperature.Value };
        if (maxTokens.HasValue)
            return new ChatCompletionRequest(model, msgs) { MaxTokens = maxTokens.Value };
        return new ChatCompletionRequest(model, msgs);
    }

    private RodiumAiClient BuildClient()
    {
        return new RodiumAiClient(o =>
        {
            o.ApiKey = EffectiveApiKey;
            o.BaseUrl = EffectiveBaseUrl;
            o.DefaultModel = EffectiveModel;
            o.Timeout = TimeSpan.FromSeconds(60);
            o.StreamTimeout = TimeSpan.FromMinutes(2);
        });
    }

    private Conversation EnsureCurrent()
    {
        EnsureAtLeastOneConversation();
        var current = Current;
        if (current is not null) return current;
        CurrentConversationId = Conversations[0].Id;
        return Conversations[0];
    }

    private void EnsureAtLeastOneConversation()
    {
        if (Conversations.Count == 0)
        {
            var conv = new Conversation { Title = "New chat" };
            Conversations.Add(conv);
            CurrentConversationId = conv.Id;
        }
    }

    private static string MakeTitle(string text)
    {
        var t = text.ReplaceLineEndings(" ").Trim();
        if (t.Length > 42) t = t[..42].TrimEnd() + "…";
        return string.IsNullOrWhiteSpace(t) ? "New chat" : t;
    }

    private void Notify()
    {
        var handlers = OnChange;
        if (handlers is null) return;
        foreach (var d in handlers.GetInvocationList().Cast<Action>())
        {
            try { d(); } catch { }
        }
    }
}
