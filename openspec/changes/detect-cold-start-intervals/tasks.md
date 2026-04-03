## 1. Project setup

- [ ] Initialize .NET 10 console project with AOT publish profile.
- [ ] Set up CLI entry point that accepts a session transcript path as argument.

## 2. Transcript parsing

- [ ] Implement Claude Code JSONL parser: read lines, detect user messages (string content vs tool_result), extract assistant message usage, deduplicate by uuid.
- [ ] Implement Codex JSONL parser: read lines, detect user_message events, extract token_count events, deduplicate by identical total_token_usage.
- [ ] Auto-detect transcript source (Claude Code vs Codex) from first line structure.

## 3. Interval computation

- [ ] Slice transcript into intervals bounded by adjacent user messages.
- [ ] Compute context window size per LLM call (Claude Code: input + cache_read + cache_create; Codex: last_token_usage.input_tokens).
- [ ] Compute `cold_start_cost_tokens` as context growth (last call context - first call context) per interval.
- [ ] For Claude Code: include subagent context growth from subagent transcript files.
- [ ] Compute `agent_output_tokens` as sum of deduplicated output_tokens per interval.
- [ ] Compute `burden_ratio`.

## 4. JSON output

- [ ] Output JSON array to stdout with fields: interval_index, user_prompt, start_time, end_time, cold_start_cost_tokens, agent_output_tokens, burden_ratio, subagent_count.

## 5. Validation

- [ ] Test against a real Claude Code session transcript.
- [ ] Test against a real Codex session transcript.
- [ ] Verify output is valid JSON consumable by jq.
