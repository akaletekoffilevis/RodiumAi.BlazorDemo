namespace RodiumAi.BlazorDemo.Models;

public sealed class ChatSettings
{
    public string ApiKey { get; set; } = "";
    public string BaseUrl { get; set; } = "https://api.rodiumai.io/v1";
    public string DefaultModel { get; set; } = "";
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }
    public string SystemPrompt { get; set; } = "";
}

public sealed class Conversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "New chat";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? Model { get; set; }
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }
    public string? SystemPrompt { get; set; }
    public List<ChatMessageEntry> Messages { get; set; } = new();
}

public sealed class ChatMessageEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Role { get; set; } = "user"; // user | assistant
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsError { get; set; }
}

public sealed class ChatExportEnvelope
{
    public int Version { get; set; } = 1;
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public List<Conversation> Conversations { get; set; } = new();
}
