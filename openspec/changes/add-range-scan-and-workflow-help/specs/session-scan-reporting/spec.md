## ADDED Requirements

### Requirement: CLI can scan transcripts over an explicit time range
The system SHALL provide a CLI command that scans local Claude Code and Codex transcripts within a user-specified time range and filters the discovered sessions to a target project path.

#### Scenario: Scan matching transcripts for a project
- **WHEN** the user runs the scan command with `from`, `to`, and `project-path`
- **THEN** the system discovers matching Claude Code and Codex sessions within that time range
- **AND** excludes sessions that are not associated with the target project
- **AND** `from` and `to` are dates in `YYYY-MM-DD` format; `to` defaults to today if omitted

#### Scenario: Filter by optional minimum cost threshold
- **WHEN** the user provides a `--min-cost` flag
- **THEN** the system SHALL exclude sessions whose highest-cost interval falls below the specified threshold from ranked output
- **AND** the flag is optional; when omitted, no minimum cost filter is applied

#### Scenario: Report discovery failures without aborting the whole scan
- **WHEN** one matching transcript cannot be read during the scan
- **THEN** the system SHALL continue scanning the remaining matching sessions
- **AND** record the failed session in the scan report with its source, transcript path, and error text

### Requirement: Scan reports rank suspicious results by session
The system SHALL emit scan reports whose primary suspicious-result ranking is session-based rather than interval-based.

#### Scenario: Represent each session by one highest-cost interval
- **WHEN** the system computes suspicious results for a scanned session
- **THEN** it SHALL select the interval with the highest `cold_start_cost_tokens` as that session's representative interval
- **AND** use `burden_ratio` as a tie-breaker when multiple intervals have the same highest cost

#### Scenario: Each session appears at most once in ranked output
- **WHEN** the system computes ranked suspicious sessions for a source
- **THEN** each session SHALL appear at most once in the ranked list
- **AND** that entry SHALL carry the session's single representative interval

#### Scenario: Keep source rankings separate
- **WHEN** the system emits ranked suspicious sessions
- **THEN** it SHALL provide separate rankings for Claude Code and Codex
- **AND** SHALL NOT merge them into one normalized cross-source ranking

### Requirement: Scan reports use a stable structured output
The system SHALL emit scan reports with a stable top-level structure suitable for downstream human or agent review.

#### Scenario: Include the core scan report fields
- **WHEN** a scan completes successfully
- **THEN** the output SHALL be a JSON object with these top-level fields: `time_window` (containing `from` and `to`), `project_path`, `sources`, and `failures`
- **AND** each entry in `sources` SHALL contain `session_count`, `interval_count`, and `ranked_sessions`
- **AND** each entry in `ranked_sessions` SHALL contain session metadata (`session_id`, `session_time`, `transcript_path`), a `session_score` (the representative interval's `cold_start_cost_tokens`), `interval_count`, and the `representative_interval` with its full metric fields

#### Scenario: Preserve single-transcript detection as the underlying primitive
- **WHEN** the scan command analyzes a discovered session
- **THEN** it SHALL derive session ranking data from the same deterministic interval detection logic used by single-transcript analysis
- **AND** SHALL NOT require a separate semantic analysis pipeline
