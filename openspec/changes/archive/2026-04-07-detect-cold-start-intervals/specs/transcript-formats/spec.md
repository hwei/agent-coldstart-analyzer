## ADDED Requirements

### Requirement: Claude Code parsing rules are treated as product behavior
The system SHALL preserve Claude Code transcript parsing rules as deterministic, source-specific behavior rather than approximating them through a flattened cross-source model.

#### Scenario: Detect external Claude Code user inputs
- **WHEN** the system parses a Claude Code transcript line with `type: "user"`
- **THEN** it SHALL treat that line as an external user input only when `message.content` is a string
- **AND** SHALL NOT treat `message.content` arrays containing tool results as new external user inputs

#### Scenario: Read Claude Code token data from assistant usage
- **WHEN** the system parses a Claude Code assistant message that includes `message.usage`
- **THEN** it SHALL compute that call's context window size as `input_tokens + cache_read_input_tokens + cache_creation_input_tokens`
- **AND** SHALL use `output_tokens` from the same usage object as the assistant output contribution for that call

#### Scenario: Deduplicate repeated Claude Code assistant lines
- **WHEN** the transcript repeats Claude Code assistant content blocks that carry the same assistant response UUID
- **THEN** the system SHALL deduplicate those lines before aggregating interval metrics

### Requirement: Codex parsing rules are treated as product behavior
The system SHALL preserve Codex transcript parsing rules as deterministic, source-specific behavior rather than rewriting them into Claude-shaped events.

#### Scenario: Detect Codex user inputs from event messages
- **WHEN** the system parses a Codex transcript line with `type: "event_msg"` and `payload.type: "user_message"`
- **THEN** it SHALL treat that line as an external user input for interval slicing

#### Scenario: Read Codex token data from token_count events
- **WHEN** the system parses a Codex transcript line with `type: "event_msg"` and `payload.type: "token_count"`
- **THEN** it SHALL read token data from `payload.info`
- **AND** SHALL use `last_token_usage.input_tokens` as the full context window size for that LLM call
- **AND** SHALL use `last_token_usage.output_tokens` as the assistant output contribution for that call

#### Scenario: Deduplicate repeated Codex token_count events
- **WHEN** multiple Codex `token_count` events carry identical `total_token_usage` values
- **THEN** the system SHALL deduplicate those events before aggregating interval metrics
