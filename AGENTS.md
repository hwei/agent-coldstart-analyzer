# agent-coldstart-analyzer

This repository is a standalone tool project. It is not a script folder inside an application repository.

## Vision

The project exists to analyze agent transcript history and identify large cold-start intervals: stretches between two user inputs where the agent spends significant context and tool budget on self-directed exploration before it can make progress.

The first target is practical and narrow:

- Support only local transcript formats from Claude Code and Codex.
- Focus only on cold-start detection.
- Produce only CLI reports.
- Prefer deterministic parsing and heuristic scoring over LLM-heavy interpretation.

This repository is not trying to become a general agent evaluation platform, a generic transcript search UI, or an automatic documentation-rewrite system.

## Product Boundary

Version 1 should answer:

- Which user-message intervals look like heavy cold starts?
- How large was the exploration cost?
- What behaviors contributed to that cost?
- What files, commands, or subagents were involved?

Version 1 should not answer:

- Whether the agent's reasoning was correct.
- Whether AGENTS.md or OpenSpec must be changed.
- Deep semantic intent beyond what can be inferred cheaply from paths, commands, and event structure.
- Cross-agent benchmarking beyond Claude Code and Codex.
- GUI or web reporting.

## Design Principles

- Parse structure first, interpret second.
- Use code to detect suspicious intervals before asking an LLM to explain them.
- Prefer cheap signals such as event types, command kinds, file paths, byte counts, and subagent activity.
- Keep reports grep-friendly and suitable for terminal use.
- Avoid speculative abstractions for future transcript providers until they are needed.

## Cold-Start Framing

For this project, a cold-start interval is typically:

- bounded by two user inputs,
- mainly driven by agent-initiated exploration,
- dominated by reading, searching, git inspection, or explorer/subagent activity,
- and large enough that better repository guidance might have reduced the cost.

This framing is intentionally operational. The tool is meant to detect expensive intervals, not to model the full quality of an agent session.

## OpenSpec Scope

OpenSpec changes in this repository should keep scope tight.

- Proposal documents should define the smallest useful CLI capability.
- Non-goals matter and should be explicit.
- If a change starts drifting toward recommendation generation, document authoring, or UI work, stop and split it into a later change.

## Collaboration Notes

- Treat transcript parsing rules as product behavior, not just implementation detail.
- When comparing Claude Code and Codex history, preserve source-specific behavior instead of flattening everything too early.
- If a future step uses LLMs, make the LLM consume precomputed summaries rather than raw full transcripts whenever possible.
