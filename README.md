# agent-coldstart-analyzer

`coldstart-analyzer` is a CLI that analyzes agent transcript history to identify expensive cold-start intervals, where the agent burns context on exploration before making progress.

This repository focuses on transcript analysis and release-ready output only. It is not a general evaluation platform, a transcript search UI, or an auto-documentation system.

## Install (Windows release)

1. Download the latest `coldstart-analyzer-win-x64-<version>.zip` from GitHub Releases.
2. Extract the archive and run `coldstart-analyzer.exe`.

## Commands

### Analyze a single transcript

```powershell
coldstart-analyzer <transcript.jsonl>
```

Example output:

```json
[
  {
    "interval_index": 0,
    "user_prompt": "Investigate why the build is failing.",
    "start_time": "2026-04-07T02:10:11.000Z",
    "end_time": "2026-04-07T02:26:42.000Z",
    "cold_start_cost_tokens": 4280,
    "agent_output_tokens": 820,
    "burden_ratio": 5.22,
    "subagent_count": 2
  }
]
```

### Scan a date range

```powershell
coldstart-analyzer scan range --from 2026-04-01 --to 2026-04-07 --project-path "F:\interesting\agent-coldstart-analyzer" --min-cost 2000
```

Example output:

```json
{
  "time_window": {
    "from": "2026-04-01",
    "to": "2026-04-07"
  },
  "project_path": "F:\\interesting\\agent-coldstart-analyzer",
  "sources": {
    "claude": {
      "session_count": 3,
      "interval_count": 11,
      "ranked_sessions": [
        {
          "session_id": "a1b2c3d4",
          "session_time": "2026-04-06T23:19:12.000Z",
          "transcript_path": "C:\\Users\\you\\.claude\\projects\\f--interesting-agent-coldstart-analyzer\\a1b2c3d4.jsonl",
          "session_score": 4280,
          "interval_count": 4,
          "representative_interval": {
            "interval_index": 1,
            "user_prompt": "Investigate why the build is failing.",
            "start_time": "2026-04-06T22:58:11.000Z",
            "end_time": "2026-04-06T23:12:42.000Z",
            "cold_start_cost_tokens": 4280,
            "agent_output_tokens": 820,
            "burden_ratio": 5.22,
            "subagent_count": 2
          }
        }
      ]
    },
    "codex": {
      "session_count": 1,
      "interval_count": 2,
      "ranked_sessions": []
    }
  },
  "failures": []
}
```

### Workflow help

```powershell
coldstart-analyzer help suspicious-session-triage
coldstart-analyzer help doc-gap-review
```

## Transcript sources

`scan range` looks for transcripts in the default locations:

- Claude Code: `~/.claude/projects/<project-key>/*.jsonl`
- Codex: `~/.codex/sessions/**/*.jsonl`

The Claude `project-key` is an encoded version of the absolute project path (for example, `F:\interesting\agent-coldstart-analyzer` becomes `f--interesting-agent-coldstart-analyzer`). Codex sessions are matched by the `cwd` recorded in the `session_meta` payload.
