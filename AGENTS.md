# agent-coldstart-analyzer

A standalone CLI tool that analyzes agent transcript history to identify expensive cold-start intervals — stretches where the agent burns context on exploration before making progress.

Not a general evaluation platform, not a transcript search UI, not an auto-documentation system.

## Collaboration Notes

- Treat transcript parsing rules as product behavior, not just implementation detail.
- When comparing Claude Code and Codex history, preserve source-specific behavior instead of flattening everything too early.
- If a future step uses LLMs, make the LLM consume precomputed summaries rather than raw full transcripts whenever possible.

## Spec Index (read on demand)

| What you need                                        | Where to look                                                |
|------------------------------------------------------|--------------------------------------------------------------|
| V1 product boundary, goals, non-goals                | `openspec/changes/detect-cold-start-intervals/proposal.md`   |
| Design principles, metric model, report shape        | `openspec/changes/detect-cold-start-intervals/design.md`     |
| Transcript format parsing rules                      | `openspec/specs/transcript-formats/spec.md`                  |
