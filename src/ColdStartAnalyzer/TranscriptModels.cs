using System.Text.Json;
using System.Text.Json.Serialization;

namespace ColdStartAnalyzer;

// ---- Claude Code models ----

public sealed class ClaudeCodeLine
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("uuid")]
    public string? Uuid { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("isSidechain")]
    public bool IsSidechain { get; set; }

    [JsonPropertyName("message")]
    public ClaudeMessage? Message { get; set; }

    [JsonPropertyName("userType")]
    public string? UserType { get; set; }
}

public sealed class ClaudeMessage
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    // content is either a string or an array - we handle both via raw element
    [JsonPropertyName("content")]
    public JsonElement Content { get; set; }

    [JsonPropertyName("usage")]
    public ClaudeUsage? Usage { get; set; }
}

public sealed class ClaudeUsage
{
    [JsonPropertyName("input_tokens")]
    public long InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public long OutputTokens { get; set; }

    [JsonPropertyName("cache_creation_input_tokens")]
    public long CacheCreationInputTokens { get; set; }

    [JsonPropertyName("cache_read_input_tokens")]
    public long CacheReadInputTokens { get; set; }
}

// ---- Codex models ----

public sealed class CodexLine
{
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("timestamp")]
    public string? Timestamp { get; set; }

    [JsonPropertyName("payload")]
    public JsonElement Payload { get; set; }
}

public sealed class CodexTokenInfo
{
    [JsonPropertyName("total_token_usage")]
    public CodexTokenUsage? TotalTokenUsage { get; set; }

    [JsonPropertyName("last_token_usage")]
    public CodexTokenUsage? LastTokenUsage { get; set; }
}

public sealed class CodexTokenUsage
{
    [JsonPropertyName("input_tokens")]
    public long InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public long OutputTokens { get; set; }

    [JsonPropertyName("reasoning_output_tokens")]
    public long ReasoningOutputTokens { get; set; }
}

// ---- Shared output model ----

public sealed class IntervalResult
{
    [JsonPropertyName("interval_index")]
    public int IntervalIndex { get; set; }

    [JsonPropertyName("user_prompt")]
    public string? UserPrompt { get; set; }

    [JsonPropertyName("start_time")]
    public string? StartTime { get; set; }

    [JsonPropertyName("end_time")]
    public string? EndTime { get; set; }

    [JsonPropertyName("cold_start_cost_tokens")]
    public long ColdStartCostTokens { get; set; }

    [JsonPropertyName("agent_output_tokens")]
    public long AgentOutputTokens { get; set; }

    [JsonPropertyName("burden_ratio")]
    public double BurdenRatio { get; set; }

    [JsonPropertyName("subagent_count")]
    public int SubagentCount { get; set; }
}

// ---- Internal interval representation ----

public sealed class ParsedInterval
{
    public string? UserPrompt { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }

    // (context_window_size, output_tokens) per deduplicated LLM call
    public List<(long ContextSize, long OutputTokens)> LlmCalls { get; set; } = new();

    // Subagent transcript paths discovered during this interval
    public List<string> SubagentPaths { get; set; } = new();
}

// ---- JSON source generation for AOT ----

[JsonSerializable(typeof(ClaudeCodeLine))]
[JsonSerializable(typeof(CodexLine))]
[JsonSerializable(typeof(CodexTokenInfo))]
[JsonSerializable(typeof(IntervalResult))]
[JsonSerializable(typeof(List<IntervalResult>))]
[JsonSourceGenerationOptions(WriteIndented = true)]
public partial class AppJsonContext : JsonSerializerContext { }
