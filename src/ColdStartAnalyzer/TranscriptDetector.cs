using System.Text.Json;

namespace ColdStartAnalyzer;

public enum TranscriptSource
{
    ClaudeCode,
    Codex,
    Unknown,
}

/// <summary>
/// Auto-detects the transcript source from the first non-empty line.
/// </summary>
public static class TranscriptDetector
{
    public static TranscriptSource Detect(string filePath)
    {
        foreach (var raw in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            try
            {
                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;

                // Codex first line has type="session_meta" with payload.model_provider
                if (root.TryGetProperty("type", out var typeEl))
                {
                    var typeStr = typeEl.GetString();
                    if (typeStr == "session_meta")
                        return TranscriptSource.Codex;

                    // Claude Code lines have type="user" or "assistant" and a "uuid" field
                    if (root.TryGetProperty("uuid", out _))
                        return TranscriptSource.ClaudeCode;

                    // Claude Code non-message lines (permission-mode, file-history-snapshot) also lack uuid
                    // but second line will have it; check payload presence
                    if (root.TryGetProperty("payload", out _))
                        return TranscriptSource.Codex;
                }
            }
            catch (JsonException)
            {
                continue;
            }

            // Try next line for more signal
            continue;
        }

        return TranscriptSource.Unknown;
    }
}
