## Context

Version 1 established the repository's core primitive: parse one Claude Code or Codex transcript, slice it into user-bounded intervals, and compute deterministic cold-start metrics. Real usage immediately exposed a second layer of work above that primitive: users need to scan many transcripts within a time range, reduce the result set to a small number of representative suspicious sessions, and then follow a repeatable review workflow to decide whether those sessions suggest documentation gaps.

The repository already has a working prototype of that layer in `openspec/changes/add-range-scan-and-workflow-help/prototypes/analyze_recent_coldstarts.py`, plus manual analysis notes from the same exploration. The design challenge is to absorb the deterministic parts of that workflow into the product without turning the CLI into an LLM orchestration system.

## Goals / Non-Goals

**Goals:**
- Add a first-class CLI command that scans transcripts over an explicit time range and filters them to a target project.
- Produce a deterministic scan report that ranks suspicious results by session, not by raw interval list order.
- Preserve the existing single-transcript detector as the implementation primitive under the new scan flow.
- Add built-in workflow help documents that explain how to use scan reports for session triage and documentation-gap review.
- Keep the new output and help stable enough to become future inputs to skill export.

**Non-Goals:**
- Running LLM or subagent analysis from inside the CLI.
- Exporting help as `SKILL.md` files in this change.
- Normalizing token values across Claude Code and Codex into one mixed ranking scale.
- Expanding the product into a generic transcript analytics platform or recommendation engine.

## Decisions

### 1. Add a `scan range` command instead of making `recent` the primary model

The CLI will expose a time-range scan surface whose core inputs are `--from`, `--to`, and `--project-path`. Relative shortcuts such as "recent N days" can be layered later, but the product model should remain absolute time ranges because they are easier to reproduce, compare, and encode in reports.

Alternative considered:
- A `scan recent --days N` surface as the primary command. Rejected because it hides the real time window and makes report comparison less explicit.

### 2. Rank suspicious results by session, using one representative interval per session

The scan report will rank sessions within each source (`claude`, `codex`) rather than ranking all intervals directly. Each session is represented by the interval with the highest `cold_start_cost_tokens`; ties are broken by `burden_ratio`.

This keeps the output aligned with actual triage behavior: reviewers usually choose a few sessions to inspect, not a flat top-N interval list that may be dominated by one long conversation.

Alternative considered:
- Keep interval-level ranking and let users deduplicate later. Rejected because it encourages repeated sampling from one session and pushes essential triage behavior back into ad hoc shell work.

### 3. Keep per-source ranking separate

The scan report will preserve separate rankings for Claude Code and Codex sessions. The tool will not attempt to normalize token counts across providers in this change. The workflow help will explicitly instruct users to review each source separately before selecting a mixed final set.

Alternative considered:
- Merge both sources into one global ranking. Rejected because token counts are provider-specific and the resulting order would imply a normalization the product does not actually support.

### 4. Make workflow help a product-native artifact

The CLI will include built-in workflow help for:
- suspicious session triage
- documentation-gap review

These help documents are canonical product content, not user-authored notes. They should be structured, stable, and tool-agnostic so that a later change can export them into skill formats without changing their semantic content.

Alternative considered:
- Skip built-in help and rely on repository docs only. Rejected because the workflow is part of product use, not just implementation background.
- Export skills immediately. Rejected because it introduces additional format, packaging, and product-surface questions that are intentionally deferred to a later change.

### 5. Treat scan reports as a first-class report type

The new command will produce a scan report with a stable top-level structure: time window, project path, per-source ranked sessions, and failures. This report type exists alongside the existing single-transcript interval report.

The scan report should be centered on `ranked_sessions`, not on a full flat interval list. A representative interval is still included inside each ranked session, but the product's triage entry point is session ranking.

This change also intentionally avoids derived labels such as `reason_flags`. The report should preserve raw deterministic metrics (`cold_start_cost_tokens`, `burden_ratio`, `subagent_count`) and the stable session ranking rule, without introducing lightweight tags that imply more explanatory certainty than the deterministic model actually provides.

Alternative considered:
- Reuse the interval report format and append more fields. Rejected because it keeps the output centered on intervals when the new product behavior is centered on sessions.

### 6. Keep the prototype script change-local and non-canonical

The existing Python prototype remains under this change's `prototypes/` directory as implementation input and historical evidence that the workflow is feasible. It is not part of the long-term product surface, and its current command-line shape and report structure are not product contracts. During apply work, useful deterministic logic may be migrated from the prototype into the formal CLI implementation, after which the prototype can be retained only as a change-local reference or removed.

Alternative considered:
- Leave the prototype in the repository-wide `tools/` directory. Rejected because it makes a change-local exploration artifact look like a maintained product tool.
- Elevate the prototype script itself into the product contract. Rejected because the contract for this change is the `scan range` command, the scan report schema, and the built-in workflow help, not the exploratory Python wrapper.

### 7. Store workflow help drafts in the change for direct reuse during apply

The change includes a dedicated draft file at `references/workflow-help-drafts.md`. Its purpose is to preserve the intended workflow text and structure so a future apply session can copy and adapt it directly into the product help implementation without reconstructing the workflow from design prose alone.

Alternative considered:
- Keep workflow help content only as prose in `design.md`. Rejected because apply work would still need to reverse-engineer concrete help text from design intent.
- Put workflow help drafts directly into the behavior specs. Rejected because the specs should define requirements, not carry long-form help copy.

## Risks / Trade-offs

- [Risk] Session-level ranking can hide secondary suspicious intervals from the same session. → Mitigation: keep the full detection primitive available and ensure the representative interval is included in the ranked session payload.
- [Risk] Built-in workflow help may drift from the actual CLI output shape over time. → Mitigation: define the scan report structure and workflow sections together in this change and treat both as product contracts.
- [Risk] The product boundary could drift toward automatic LLM reasoning. → Mitigation: explicitly keep the CLI deterministic and frame workflow help as guidance for downstream human/agent use, not as executable model orchestration.
- [Risk] Active transcript files may be locked during scanning. → Mitigation: represent read failures explicitly in the scan report instead of failing the entire command.
