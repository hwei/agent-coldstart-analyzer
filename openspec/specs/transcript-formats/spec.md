# Transcript Format Reference

This document describes the local transcript formats for Claude Code and Codex CLI as observed on a Windows system (April 2026). Both formats are JSONL (one JSON object per line, chronologically ordered).

## Claude Code

### Storage Location

```
~/.claude/projects/{project-hash}/{session-uuid}.jsonl
```

- `{project-hash}` is a filesystem-path encoding (e.g. `F--interesting-agent-coldstart-analyzer`).
- One `.jsonl` file per session.
- Subagent transcripts are stored separately: `{session-uuid}/subagents/agent-{hash}.jsonl`.

### Line Schema

Every line contains at least:

| Field         | Type    | Description                          |
|---------------|---------|--------------------------------------|
| `type`        | string  | `"user"` or `"assistant"`            |
| `uuid`        | string  | Unique message ID                    |
| `parentUuid`  | string  | Links to previous message            |
| `timestamp`   | string  | ISO 8601                             |
| `sessionId`   | string  | Session UUID                         |
| `isSidechain` | boolean | `true` for subagent messages         |

### User Message (External Input)

```json
{
  "type": "user",
  "message": { "role": "user", "content": "user's text" },
  "userType": "external",
  "timestamp": "...",
  "uuid": "...",
  "isSidechain": false
}
```

### User Message (Tool Result)

Same `type: "user"` but content is an array:

```json
{
  "type": "user",
  "message": {
    "role": "user",
    "content": [
      { "type": "tool_result", "tool_use_id": "...", "content": "..." }
    ]
  },
  "toolUseResult": { "type": "text", "sourceToolAssistantUUID": "..." }
}
```

**Parsing rule**: A `type: "user"` line is an external user input only when `message.content` is a string (not an array of tool results).

### Assistant Message

```json
{
  "type": "assistant",
  "message": {
    "role": "assistant",
    "content": [
      { "type": "thinking", "thinking": "..." },
      { "type": "tool_use", "id": "...", "name": "ToolName", "input": {} },
      { "type": "text", "text": "visible response" }
    ],
    "usage": {
      "input_tokens": 123,
      "output_tokens": 45,
      "cache_creation_input_tokens": 0,
      "cache_read_input_tokens": 0
    }
  }
}
```

**Token data**: Available in `message.usage` on every assistant message.

**Context window size**: `input_tokens + cache_read_input_tokens + cache_creation_input_tokens`. Each value represents the full context window for that LLM call, not an incremental delta.

**Deduplication**: A single assistant response with multiple content blocks (thinking + tool_use + text) may produce multiple JSONL lines with identical `usage` values. Deduplicate by `uuid` or by identical `usage` objects before aggregating.

### Subagent Messages

Stored in separate files under `subagents/`. Messages inside have `isSidechain: true` and an `agentId` field linking back to the parent session.

### Other Line Types

- `file-history-snapshot`: Periodic file backup checkpoints. Not relevant for interval analysis.

---

## Codex CLI

### Storage Location

```
~/.codex/sessions/YYYY/MM/DD/rollout-{ISO-timestamp}-{session-uuid}.jsonl
~/.codex/archived_sessions/   (same format, closed sessions)
```

One `.jsonl` file per session. No separate subagent files observed.

### Line Schema

Every line contains at least:

| Field       | Type   | Description                                      |
|-------------|--------|--------------------------------------------------|
| `type`      | string | `"session_meta"`, `"event_msg"`, `"response_item"`, `"turn_context"`, `"reasoning"` |
| `timestamp` | string | ISO 8601                                         |
| `payload`   | object | Event-specific data                              |

### Session Metadata (First Line)

```json
{
  "type": "session_meta",
  "timestamp": "...",
  "payload": {
    "id": "session-uuid",
    "cwd": "...",
    "cli_version": "0.104.0",
    "model_provider": "openai",
    "git": { "commit_hash": "...", "branch": "...", "repository_url": "..." }
  }
}
```

### User Message

```json
{
  "type": "event_msg",
  "timestamp": "...",
  "payload": { "type": "user_message", "message": "user's text" }
}
```

**Parsing rule**: `type == "event_msg"` and `payload.type == "user_message"`.

### Assistant Message

```json
{
  "type": "response_item",
  "timestamp": "...",
  "payload": {
    "type": "message",
    "role": "developer",
    "content": [ { "type": "input_text", "text": "..." } ]
  }
}
```

### Function Call / Result

```json
{
  "type": "response_item",
  "payload": { "type": "function_call", "name": "shell_command", "arguments": "...", "call_id": "..." }
}
```

```json
{
  "type": "response_item",
  "payload": { "type": "function_call_output", "call_id": "...", "output": "..." }
}
```

### Token Count

```json
{
  "type": "event_msg",
  "payload": {
    "type": "token_count",
    "info": {
      "total_token_usage": { "input_tokens": 93751, "output_tokens": 3329, "reasoning_output_tokens": 2048 },
      "last_token_usage": { "input_tokens": 21336, "output_tokens": 2716, "reasoning_output_tokens": 1728 }
    }
  }
}
```

**Token data**: Available as standalone `token_count` events. `last_token_usage` corresponds to the most recent LLM call (full context window, not incremental); `total_token_usage` is a running sum of all `last_token_usage` values.

**Context window size**: `last_token_usage.input_tokens` is the full context window for that single call. To compute context growth across an interval, diff consecutive `total_token_usage.input_tokens` values.

**Deduplication**: Each `token_count` event may appear duplicated (observed in practice). Deduplicate by identical `total_token_usage` values before computing diffs.

### Other Event Types

- `turn_context`: Turn-level metadata (model, cwd, approval policy). Useful for context, not for cost calculation.
- `reasoning`: Raw reasoning tokens. Not relevant for interval cost metrics.
- `task_started` / `task_complete`: Task lifecycle events.

---

## Cross-Format Comparison

| Concern                  | Claude Code                        | Codex CLI                             |
|--------------------------|------------------------------------|---------------------------------------|
| User message detection   | `type:"user"` + content is string  | `event_msg` + `payload.type:"user_message"` |
| Token data location      | `message.usage` on assistant msg   | Standalone `token_count` event        |
| Token fields             | `input_tokens`, `output_tokens`    | `input_tokens`, `output_tokens`, `reasoning_output_tokens` |
| Subagent tracking        | Separate files, `isSidechain`      | No subagent mechanism observed        |
| Session identification   | `sessionId` field in every line    | Filename contains session UUID        |
| Timestamp format         | ISO 8601                           | ISO 8601                              |
