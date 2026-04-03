## 1. Project setup

- [x] Initialize .NET 10 console project with AOT publish profile.
- [x] Set up CLI entry point that accepts a session transcript path as argument.

## 2. Transcript parsing

- [x] Implement Claude Code JSONL parser: read lines, detect user messages (string content vs tool_result), extract assistant message usage, deduplicate by uuid.
- [x] Implement Codex JSONL parser: read lines, detect user_message events, extract token_count events, deduplicate by identical total_token_usage.
- [x] Auto-detect transcript source (Claude Code vs Codex) from first line structure.

## 3. Interval computation

- [x] Slice transcript into intervals bounded by adjacent user messages.
- [x] Compute context window size per LLM call (Claude Code: input + cache_read + cache_create; Codex: last_token_usage.input_tokens).
- [x] Compute `cold_start_cost_tokens` as context growth (last call context - first call context) per interval.
- [x] For Claude Code: include subagent context growth from subagent transcript files.
- [x] Compute `agent_output_tokens` as sum of deduplicated output_tokens per interval.
- [x] Compute `burden_ratio`.

## 4. JSON output

- [x] Output JSON array to stdout with fields: interval_index, user_prompt, start_time, end_time, cold_start_cost_tokens, agent_output_tokens, burden_ratio, subagent_count.

## 5. Validation

- [x] Test against a real Claude Code session transcript.
- [x] Test against a real Codex session transcript.
- [x] Verify output is valid JSON consumable by jq.
