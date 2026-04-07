## Why

The current product can detect cold-start intervals from a single transcript, but the real review workflow starts one level higher: scanning a project across a time range, selecting representative suspicious sessions, and then reviewing those sessions for documentation gaps. That higher-level workflow has already been validated by a change-local prototype script, but it is not yet part of the product surface, which makes it harder to reuse, explain, and evolve.

## What Changes

- Add a first-class CLI scan command that discovers Claude Code and Codex transcripts within a user-specified time range, filters them to a target project, and runs the existing single-transcript detector across all matching sessions.
- Add a deterministic scan report format that ranks suspicious results by session rather than by interval, using each session's highest-cost interval as its representative sample.
- Add built-in workflow help documents that explain how to triage suspicious sessions and how to review a selected session for likely documentation gaps.
- Keep the existing single-transcript detector intact as the underlying primitive for multi-session scanning.
- Treat the existing prototype script as migration input for implementation, not as a long-term product interface.
- Explicitly defer skill export, LLM orchestration, and automatic documentation recommendations to later changes.

## Capabilities

### New Capabilities
- `session-scan-reporting`: Scan transcripts over a time range and emit a project-scoped report of ranked suspicious sessions.
- `workflow-help`: Publish built-in workflow help for suspicious-session triage and documentation-gap review.

### Modified Capabilities
- None.

## Impact

- Affected code: CLI entrypoint and reporting flow in `src/ColdStartAnalyzer/`
- Change-local prototype: `openspec/changes/add-range-scan-and-workflow-help/prototypes/analyze_recent_coldstarts.py`
- New or migrated logic: transcript discovery, project filtering, session-level ranking, scan report serialization
- User-facing behavior: new `scan range` command and new workflow-oriented help surfaces
- Dependencies: continues to rely only on local transcript files and deterministic analysis; no new external services
