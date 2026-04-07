# detect-cold-start-intervals

## Why

The ultimate goal of this project is to identify gaps in AGENTS.md and project documentation that cause agents to waste context on unnecessary exploration. That goal is broad, so this repository approaches it in stages:

1. **V1 (this change):** Use deterministic code to locate candidate cold-start intervals — stretches between two user inputs where the agent consumes disproportionate context relative to its output. V1 casts a wide net intentionally; it is a cost-anomaly filter, not a root-cause analyzer.
2. **Future (V2+):** Use LLM reasoning to examine each candidate, distinguish genuine cold starts from legitimate deep work, and trace root causes back to specific documentation gaps.

V1 exists to produce a reliable, cheap candidate list that later stages can consume. It does not need to be actionable on its own.

## What Changes

- Add a first-class OpenSpec change for version 1 cold-start detection.
- Define interval boundaries as the span between two adjacent user inputs.
- Define version 1 metrics around byte-based cost rather than tool-type heuristics.
- Scope the product to local Claude Code and Codex transcript formats only.
- Scope the output to terminal-friendly CLI reports only.

## Non-Goals

- No GUI or web UI.
- No automatic AGENTS.md or OpenSpec recommendation generation.
- No broad multi-agent support beyond Claude Code and Codex.
- No attempt to judge reasoning correctness or code quality.
- No fine-grained semantic classification of tools, files, or exploration topics in version 1.

## Success Criteria

- A new session can read the change artifacts and immediately understand the version 1 product boundary.
- The version 1 metric model is explicit enough that implementation can begin without re-litigating the meaning of "cold start".
- The change prevents scope drift toward a generic transcript analytics platform.
