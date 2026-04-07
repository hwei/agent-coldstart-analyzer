# Workflow Help Drafts

This file contains the canonical draft text for the built-in workflow help introduced by this change. It is change-local reference material for apply work. The product contract remains the workflow-help spec and the final CLI help surface.

## Workflow: suspicious-session-triage

### Purpose
Select a small number of representative suspicious sessions from a scan report.

### When To Use
Use after `scan range` when you want one to three sessions for deeper review.

### Inputs
- one scan report JSON
- optional target source (`claude` or `codex`)

### Core Rule
Rank by session, not by interval. Each session is represented by its highest-cost interval.

### Steps
1. Read `sources.<source>.ranked_sessions`.
2. Review Claude Code and Codex separately before mixed final selection.
3. Prefer the top-ranked sessions in each source.
4. Read each representative interval's prompt and metrics.
5. Select up to three sessions total for deeper analysis.
6. Do not compare Claude Code and Codex token values as if they were normalized.

### What To Prefer
- high `cold_start_cost_tokens`
- prompts that sound investigative or orientation-heavy
- Claude sessions with meaningful subagent activity
- sessions whose representative interval appears before clear progress

### What To Deprioritize
- sessions dominated by implementation churn
- sessions dominated by artifact writing
- sessions where high burden appears to come only from tiny output

### Output Contract
For each selected session, record:
- source
- session_id
- why selected
- representative_interval summary

These output contracts are structured so that both human reviewers and future automated consumers (e.g., LLM-based skill pipelines) can use the same format without translation.

### Failure Modes
- active transcript file locked
- too many top sessions from one source
- mixed-source ranking misuse

## Workflow: doc-gap-review

### Purpose
Judge whether a suspicious session likely reflects missing or weak project documentation.

### When To Use
Use after selecting one representative suspicious session.

### Inputs
- one ranked session from a scan report
- the session transcript
- project `AGENTS.md`
- project `README` / `docs`
- optional related design/spec documents

### Core Question
Did the agent spend significant cost locating entry points, reconstructing mechanism chains, or discovering validation steps that project docs could have provided?

### Steps
1. Read the representative interval prompt.
2. Inspect transcript context around that interval.
3. Identify where the exploration cost went.
4. Check whether the needed knowledge already exists in project docs.
5. Separate documentation gaps from intrinsic task complexity.
6. Propose concrete document targets to improve.
7. Report confidence.

### Signs Of A Documentation Gap
- the agent spends time finding the right files or commands
- the agent rebuilds a cross-file mechanism chain from source
- validation setup is discovered ad hoc
- the transcript shows speculative reasoning before evidence
- the missing knowledge could plausibly fit in AGENTS, README, or docs

### Signs Of A Non-Doc Factor
- runtime-only debugging dominates
- environment instability dominates
- implementation work dominates
- review or artifact generation dominates
- the task is inherently cross-layer and complex

### Output Contract
Return:
- root_cause_guess
- doc_gap_candidates
- non_doc_factors
- recommended_doc_targets
- confidence

These output contracts are structured so that both human reviewers and future automated consumers (e.g., LLM-based skill pipelines) can use the same format without translation.
