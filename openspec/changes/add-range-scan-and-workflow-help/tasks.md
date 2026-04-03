## 1. Scan Range Command

- [ ] 1.1 Review the change-local prototype script and extract the deterministic scan behaviors that belong in the formal CLI.
- [ ] 1.2 Extend the CLI entrypoint to support a `scan range` command with `--from` and `--to` (YYYY-MM-DD dates, `--to` defaults to today), `--project-path`, and an optional `--min-cost` filter.
- [ ] 1.3 Implement transcript discovery for Claude Code and Codex over a time range, including project-path filtering and per-session metadata capture.
- [ ] 1.4 Reuse the existing single-transcript detection flow to analyze each discovered session and continue past unreadable transcripts while recording failures.

## 2. Scan Report Model

- [ ] 2.1 Define and serialize the scan report structure with time window, project path, per-source session counts, ranked sessions, and failures. Keep the report centered on `ranked_sessions` and avoid derived `reason_flags` in this change.
- [ ] 2.2 Implement per-source session ranking using each session's highest `cold_start_cost_tokens` interval as the representative interval, with `burden_ratio` as the tie-breaker.
- [ ] 2.3 Add regression coverage for session-based ranking, source separation, and failure recording.

## 3. Workflow Help

- [ ] 3.1 Add built-in workflow help surfaces for `suspicious-session-triage` and `doc-gap-review`, accessible via `coldstart help <workflow-name>`.
- [ ] 3.2 Use `references/workflow-help-drafts.md` as the canonical draft source when writing the built-in help content.
- [ ] 3.3 Write stable canonical help content for both workflows, including inputs, core rules, steps, and output expectations.
- [ ] 3.4 Add validation coverage to ensure workflow help remains accessible and aligned with the scan report model.
