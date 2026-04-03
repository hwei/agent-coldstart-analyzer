# detect-cold-start-intervals Design

## Design Principles

- Parse structure first, interpret second.
- Use code to detect suspicious intervals before asking an LLM to explain them.
- Prefer cheap signals such as event types, command kinds, file paths, byte counts, and subagent activity.
- Keep reports grep-friendly and suitable for terminal use.
- Avoid speculative abstractions for future transcript providers until they are needed.

## Overview

Version 1 is the first stage in a two-stage pipeline. Its job is candidate detection: find intervals that look expensive, so that a future LLM-based stage can determine which are genuine cold starts and why.

Version 1 treats this as an interval-cost problem, not a semantic tool-analysis problem. The system reads local transcript history, slices it into intervals bounded by adjacent user messages, and computes a small set of token-based metrics that describe how much autonomous context the agent consumed before it produced output.

For transcript format details, see `openspec/specs/transcript-formats/spec.md`.

## Core Model

### Interval

An interval is defined strictly as the span between two adjacent user inputs.

There is no additional phase segmentation inside an interval in version 1.

### Cold Start Cost

`cold_start_cost_tokens` is the context growth incurred inside one interval, measured in tokens.

For version 1:

`cold_start_cost_tokens = main_agent_context_growth + subagent_context_growth`

Where:

- `main_agent_context_growth` is the difference in context window size between the last and first LLM call in the interval. This captures everything that expanded the context: agent output, tool results (file reads, search results, command output), and framework overhead.
- `subagent_context_growth` is the total context growth across all subagent transcripts associated with the interval. Applies to Claude Code only; Codex has no subagent mechanism.
- Double counting is acceptable. If a subagent result is later fed back into the main agent, that reflects real total cost.

Context window size per call:

- Claude Code: `input_tokens + cache_read_input_tokens + cache_creation_input_tokens` from `message.usage` on each assistant message.
- Codex: `last_token_usage.input_tokens` from `token_count` events. Alternatively, diff consecutive `total_token_usage.input_tokens` values.

Note: Each LLM call's input token count represents the full context window, not an incremental value. Adjacent assistant messages with identical `usage` values are duplicates (multiple content blocks in one response) and should be deduplicated.

### Agent Output

`agent_output_tokens` is the total output produced by the agent during the interval, measured in tokens.

For version 1 it includes only:

- `output_tokens` from assistant messages

For version 1 it excludes:

- file-write content (would require parsing tool_use arguments; deferred to V2)
- tool call arguments
- framework control messages

This is a deliberate simplification. V1 is a candidate filter; precise output attribution is a V2 concern.

### Burden Ratio

`burden_ratio = cold_start_cost_tokens / max(agent_output_tokens, floor)`

The `floor` exists only to avoid division-by-zero behavior when output is very small or empty.

Version 1 should report `burden_ratio` as a derived metric rather than using an opaque weighted score.

## Why Tokens

Version 1 uses token counts rather than byte measurement because:

- Both Claude Code and Codex transcripts already include pre-computed token counts. Reading a field is cheaper than computing string byte lengths.
- Tokens reflect actual LLM context consumption more accurately than bytes, especially across languages (Chinese vs English) and content types (code vs prose).
- Token counts are not comparable across providers (Anthropic vs OpenAI tokenizers), but V1 analyzes sessions individually, not cross-source, so this is not a problem.

The goal is cheap candidate filtering, not perfect cost reconstruction. Over-counting is acceptable at this stage; the LLM-based stage can refine later.

## Why Not Tool Heuristics

Version 1 deliberately does not depend on detailed tool taxonomy such as "read", "search", or "git inspect".

Reasons:

- Claude Code and Codex transcript structures differ
- tool semantics are harder to normalize than token volume
- the product question is fundamentally about autonomous context cost, not tool categories

Tool or path classification can be added later as explanatory metadata, but it is not part of the version 1 core metric model.

## Version 1 Report Shape

Output is a JSON array to stdout. Each element represents one interval with these fields:

- `interval_index`
- `user_prompt`
- `start_time`
- `end_time`
- `cold_start_cost_tokens`
- `agent_output_tokens`
- `burden_ratio`
- `subagent_count`

The CLI does not implement sorting, filtering, or human-readable formatting. Users compose with `jq` for these needs.

## Boundaries

Version 1 supports only:

- local Claude Code transcript formats
- local Codex transcript formats
- cold-start interval detection
- CLI reporting

Version 1 does not attempt to:

- explain whether the agent was correct
- classify repository knowledge gaps
- recommend documentation changes automatically
- support arbitrary future transcript providers
