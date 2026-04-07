## ADDED Requirements

### Requirement: CLI analyzes one transcript and emits a deterministic interval report
The system SHALL accept a local transcript path as the primary CLI input, analyze that transcript as either a Claude Code or Codex session, and emit a JSON interval report to stdout.

#### Scenario: Analyze one supported transcript file
- **WHEN** the user runs the CLI with a path to one supported transcript file
- **THEN** the system SHALL auto-detect whether the file is a Claude Code or Codex transcript from its JSONL structure
- **AND** SHALL analyze that transcript using the source-specific parser for the detected format
- **AND** SHALL write the interval report as a JSON array to stdout

#### Scenario: Reject unreadable or unsupported transcript input
- **WHEN** the user provides a path that does not exist
- **THEN** the system SHALL fail with an error instead of producing a partial report

- **WHEN** the user provides a JSONL file whose source cannot be detected as Claude Code or Codex
- **THEN** the system SHALL fail with an error indicating that the transcript source could not be detected

### Requirement: Interval reports are bounded by adjacent user inputs
The system SHALL model one interval as the span between two adjacent external user inputs and compute report entries from those intervals.

#### Scenario: Start a new interval on each external user input
- **WHEN** the parser encounters an external user input in the transcript
- **THEN** the system SHALL start a new interval at that message timestamp
- **AND** SHALL close the previous interval at the next external user input timestamp when one exists

#### Scenario: Keep the final open interval
- **WHEN** the transcript ends after an interval has started and no later user input closes it
- **THEN** the system SHALL still include that final interval in the output

#### Scenario: Emit the stable interval report fields
- **WHEN** the system emits one interval result
- **THEN** that JSON object SHALL include `interval_index`, `user_prompt`, `start_time`, `end_time`, `cold_start_cost_tokens`, `agent_output_tokens`, `burden_ratio`, and `subagent_count`
- **AND** the CLI SHALL keep the single-transcript output machine-readable rather than adding a separate human-formatted report mode in this change

### Requirement: Interval metrics use deterministic context-growth rules
The system SHALL compute cold-start metrics from deduplicated LLM-call data rather than from tool-taxonomy heuristics.

#### Scenario: Compute cold start cost from context growth
- **WHEN** the system computes metrics for an interval that contains one or more deduplicated LLM calls
- **THEN** it SHALL compute main-agent context growth as the last call context window size minus the first call context window size
- **AND** SHALL clamp negative growth to zero
- **AND** SHALL report `cold_start_cost_tokens` as main-agent context growth plus any Claude Code subagent context growth assigned to that interval

#### Scenario: Compute agent output and burden ratio
- **WHEN** the system computes metrics for an interval
- **THEN** it SHALL compute `agent_output_tokens` as the sum of deduplicated assistant `output_tokens` values for that interval
- **AND** SHALL compute `burden_ratio` as `cold_start_cost_tokens / max(agent_output_tokens, floor)`
- **AND** SHALL report `subagent_count` as the count of Claude Code subagent transcript files assigned to that interval

#### Scenario: Preserve source-specific subagent behavior
- **WHEN** the analyzed transcript source is Claude Code and subagent transcript files are present
- **THEN** the system SHALL include subagent context growth in the interval's cold-start cost

- **WHEN** the analyzed transcript source is Codex
- **THEN** the system SHALL report `subagent_count` as zero and SHALL NOT invent an equivalent subagent mechanism
