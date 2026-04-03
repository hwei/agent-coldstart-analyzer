using System.Text.Json;

namespace ColdStartAnalyzer;

public static class TranscriptDiscovery
{
    public static string GetDefaultClaudeRoot()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");
    }

    public static string GetDefaultCodexRoot()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "sessions");
    }

    public static (List<DiscoveredSession> Sessions, List<ScanFailure> Failures) Discover(ScanRangeOptions options)
    {
        var sessions = new List<DiscoveredSession>();

        sessions.AddRange(DiscoverClaudeSessions(options));
        sessions.AddRange(DiscoverCodexSessions(options));

        return (sessions, []);
    }

    private static List<DiscoveredSession> DiscoverClaudeSessions(ScanRangeOptions options)
    {
        var results = new List<DiscoveredSession>();
        string rootPath = Path.GetFullPath(options.ClaudeRoot);
        if (!Directory.Exists(rootPath))
        {
            return results;
        }

        string projectKey = EncodeClaudeProjectKey(options.ProjectPath);
        string projectDir = Path.Combine(rootPath, projectKey);
        if (!Directory.Exists(projectDir))
        {
            return results;
        }

        foreach (var transcriptPath in Directory.EnumerateFiles(projectDir, "*.jsonl"))
        {
            DateTimeOffset sessionTime;
            try
            {
                sessionTime = File.GetLastWriteTimeUtc(transcriptPath);
            }
            catch
            {
                continue;
            }

            if (!IsWithinRange(sessionTime, options.FromDate, options.ToDate))
            {
                continue;
            }

            results.Add(new DiscoveredSession(
                TranscriptSource.ClaudeCode,
                Path.GetFileNameWithoutExtension(transcriptPath),
                sessionTime,
                transcriptPath));
        }

        return results;
    }

    private static List<DiscoveredSession> DiscoverCodexSessions(ScanRangeOptions options)
    {
        var results = new List<DiscoveredSession>();
        string rootPath = Path.GetFullPath(options.CodexRoot);
        if (!Directory.Exists(rootPath))
        {
            return results;
        }

        string targetProject = NormalizePathForComparison(options.ProjectPath);
        var comparer = PathComparer();

        foreach (var transcriptPath in Directory.EnumerateFiles(rootPath, "*.jsonl", SearchOption.AllDirectories))
        {
            try
            {
                if (!TryReadFirstJsonObjectLine(transcriptPath, out var firstLine))
                {
                    continue;
                }

                if (!firstLine.TryGetProperty("type", out var typeElement) ||
                    typeElement.GetString() != "session_meta")
                {
                    continue;
                }

                if (!firstLine.TryGetProperty("payload", out var payload) ||
                    payload.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!payload.TryGetProperty("cwd", out var cwdElement))
                {
                    continue;
                }

                var cwd = cwdElement.GetString();
                if (string.IsNullOrWhiteSpace(cwd))
                {
                    continue;
                }

                if (!comparer.Equals(NormalizePathForComparison(cwd), targetProject))
                {
                    continue;
                }

                DateTimeOffset sessionTime = ParseSessionMetaTimestamp(payload, transcriptPath);
                if (!IsWithinRange(sessionTime, options.FromDate, options.ToDate))
                {
                    continue;
                }

                string sessionId = payload.TryGetProperty("id", out var idElement) && !string.IsNullOrWhiteSpace(idElement.GetString())
                    ? idElement.GetString()!
                    : Path.GetFileNameWithoutExtension(transcriptPath);

                results.Add(new DiscoveredSession(
                    TranscriptSource.Codex,
                    sessionId,
                    sessionTime,
                    transcriptPath));
            }
            catch
            {
                continue;
            }
        }

        return results;
    }

    private static DateTimeOffset ParseSessionMetaTimestamp(JsonElement payload, string transcriptPath)
    {
        if (payload.TryGetProperty("timestamp", out var timestampElement))
        {
            var timestampText = timestampElement.GetString();
            if (!string.IsNullOrWhiteSpace(timestampText) &&
                DateTimeOffset.TryParse(timestampText, out var parsed))
            {
                return parsed.ToUniversalTime();
            }
        }

        return File.GetLastWriteTimeUtc(transcriptPath);
    }

    private static bool TryReadFirstJsonObjectLine(string transcriptPath, out JsonElement line)
    {
        line = default;
        foreach (var raw in File.ReadLines(transcriptPath))
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            using var document = JsonDocument.Parse(raw);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                line = document.RootElement.Clone();
                return true;
            }

            return false;
        }

        return false;
    }

    private static bool IsWithinRange(DateTimeOffset sessionTime, DateOnly fromDate, DateOnly toDate)
    {
        var localDate = DateOnly.FromDateTime(sessionTime.ToLocalTime().DateTime);
        return localDate >= fromDate && localDate <= toDate;
    }

    private static string NormalizePathForComparison(string value)
    {
        string fullPath = Path.GetFullPath(value);
        string normalized = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return normalized.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }

    private static StringComparer PathComparer()
    {
        return OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    }

    private static string EncodeClaudeProjectKey(string projectPath)
    {
        string normalized = Path.GetFullPath(projectPath).Replace('/', '\\').ToLowerInvariant();
        string drive = Path.GetPathRoot(normalized) ?? string.Empty;
        string driveLetter = drive.Length >= 1 ? drive[..1] : string.Empty;
        string rest = normalized;
        if (!string.IsNullOrEmpty(drive))
        {
            rest = normalized[drive.Length..];
        }

        string body = rest.TrimStart('\\').Replace(":", string.Empty).Replace("\\", "-");
        return $"{driveLetter}--{body}";
    }
}
