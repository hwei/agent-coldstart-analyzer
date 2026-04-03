#!/usr/bin/env python3
from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone
from pathlib import Path
from typing import Any


UTC = timezone.utc


@dataclass
class SessionRecord:
    source: str
    transcript_path: Path
    session_id: str
    project_key: str
    session_time: datetime | None
    cwd: str | None


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Analyze recent Claude Code and Codex transcripts for cold-start intervals."
    )
    parser.add_argument(
        "--project-path",
        required=True,
        help="Absolute project path used to filter relevant transcripts.",
    )
    parser.add_argument(
        "--days",
        type=int,
        default=7,
        help="Look back this many days from now. Default: 7.",
    )
    parser.add_argument(
        "--claude-root",
        default=str(Path.home() / ".claude" / "projects"),
        help="Claude projects root. Default: ~/.claude/projects",
    )
    parser.add_argument(
        "--codex-root",
        default=str(Path.home() / ".codex" / "sessions"),
        help="Codex sessions root. Default: ~/.codex/sessions",
    )
    parser.add_argument(
        "--analyzer-project",
        default=str(Path("src") / "ColdStartAnalyzer" / "ColdStartAnalyzer.csproj"),
        help="Path to the analyzer csproj. Default: src/ColdStartAnalyzer/ColdStartAnalyzer.csproj",
    )
    parser.add_argument(
        "--top-per-source",
        type=int,
        default=8,
        help="How many suspicious intervals to keep per source. Default: 8.",
    )
    parser.add_argument(
        "--min-cost",
        type=int,
        default=2000,
        help="Minimum cold_start_cost_tokens for suspicious candidates. Default: 2000.",
    )
    parser.add_argument(
        "--output",
        help="Write the aggregate report JSON to this file.",
    )
    return parser.parse_args()


def utc_now() -> datetime:
    return datetime.now(tz=UTC)


def normalize_windows_path(value: str) -> str:
    return str(Path(value).resolve()).lower().replace("/", "\\")


def encode_claude_project_key(project_path: str) -> str:
    normalized = normalize_windows_path(project_path)
    drive, rest = os.path.splitdrive(normalized)
    drive_letter = drive[:1]
    body = rest.lstrip("\\").replace(":", "").replace("\\", "-")
    return f"{drive_letter}--{body}"


def parse_iso_datetime(value: str | None) -> datetime | None:
    if not value:
        return None
    text = value.strip()
    if not text:
        return None
    if text.endswith("Z"):
        text = text[:-1] + "+00:00"
    try:
        return datetime.fromisoformat(text).astimezone(UTC)
    except ValueError:
        return None


def load_first_json_line(path: Path) -> dict[str, Any] | None:
    try:
        with path.open("r", encoding="utf-8") as handle:
            for raw in handle:
                raw = raw.strip()
                if not raw:
                    continue
                try:
                    value = json.loads(raw)
                except json.JSONDecodeError:
                    return None
                if isinstance(value, dict):
                    return value
                return None
    except OSError:
        return None
    return None


def discover_claude_sessions(
    claude_root: Path, project_path: str, cutoff: datetime
) -> list[SessionRecord]:
    project_key = encode_claude_project_key(project_path)
    project_dir = claude_root / project_key
    if not project_dir.exists():
        return []

    sessions: list[SessionRecord] = []
    for transcript in sorted(project_dir.glob("*.jsonl")):
        try:
            modified = datetime.fromtimestamp(transcript.stat().st_mtime, tz=UTC)
        except OSError:
            continue
        if modified < cutoff:
            continue
        sessions.append(
            SessionRecord(
                source="claude",
                transcript_path=transcript,
                session_id=transcript.stem,
                project_key=project_key,
                session_time=modified,
                cwd=project_path,
            )
        )
    return sessions


def discover_codex_sessions(
    codex_root: Path, project_path: str, cutoff: datetime
) -> list[SessionRecord]:
    wanted_cwd = normalize_windows_path(project_path)
    sessions: list[SessionRecord] = []
    for transcript in sorted(codex_root.rglob("*.jsonl")):
        first = load_first_json_line(transcript)
        if not first or first.get("type") != "session_meta":
            continue

        payload = first.get("payload")
        if not isinstance(payload, dict):
            continue
        cwd = payload.get("cwd")
        if not isinstance(cwd, str):
            continue
        if normalize_windows_path(cwd) != wanted_cwd:
            continue

        session_time = parse_iso_datetime(payload.get("timestamp"))
        if session_time is None:
            try:
                session_time = datetime.fromtimestamp(transcript.stat().st_mtime, tz=UTC)
            except OSError:
                session_time = None
        if session_time is None or session_time < cutoff:
            continue

        session_id = str(payload.get("id") or transcript.stem)
        sessions.append(
            SessionRecord(
                source="codex",
                transcript_path=transcript,
                session_id=session_id,
                project_key=wanted_cwd,
                session_time=session_time,
                cwd=cwd,
            )
        )
    return sessions


def run_analyzer(analyzer_project: Path, transcript_path: Path) -> list[dict[str, Any]]:
    command = [
        "dotnet",
        "run",
        "--no-build",
        "--project",
        str(analyzer_project),
        "--",
        str(transcript_path),
    ]
    completed = subprocess.run(
        command,
        capture_output=True,
        text=True,
        encoding="utf-8",
        check=False,
    )
    if completed.returncode != 0:
        message = completed.stderr.strip() or completed.stdout.strip() or "unknown error"
        raise RuntimeError(f"Analyzer failed for {transcript_path}: {message}")
    payload = json.loads(completed.stdout)
    if not isinstance(payload, list):
        raise RuntimeError(f"Unexpected analyzer output for {transcript_path}")
    return payload


def ensure_analyzer_build(analyzer_project: Path) -> None:
    command = ["dotnet", "build", str(analyzer_project), "-nologo"]
    completed = subprocess.run(
        command,
        capture_output=True,
        text=True,
        encoding="utf-8",
        check=False,
    )
    if completed.returncode != 0:
        message = completed.stderr.strip() or completed.stdout.strip() or "unknown error"
        raise RuntimeError(f"Analyzer build failed: {message}")


def build_interval_records(
    sessions: list[SessionRecord], analyzer_project: Path
) -> tuple[list[dict[str, Any]], list[dict[str, Any]]]:
    interval_records: list[dict[str, Any]] = []
    failures: list[dict[str, Any]] = []
    for session in sessions:
        try:
            intervals = run_analyzer(analyzer_project, session.transcript_path)
        except RuntimeError as exc:
            failures.append(
                {
                    "source": session.source,
                    "session_id": session.session_id,
                    "transcript_path": str(session.transcript_path),
                    "error": str(exc),
                }
            )
            continue
        for interval in intervals:
            record = dict(interval)
            record["source"] = session.source
            record["session_id"] = session.session_id
            record["session_time"] = (
                session.session_time.isoformat().replace("+00:00", "Z")
                if session.session_time
                else None
            )
            record["transcript_path"] = str(session.transcript_path)
            record["cwd"] = session.cwd
            interval_records.append(record)
    return interval_records, failures


def safe_number(value: Any) -> float:
    if isinstance(value, (int, float)):
        return float(value)
    return 0.0


def sort_suspicious(records: list[dict[str, Any]]) -> list[dict[str, Any]]:
    return sorted(
        records,
        key=lambda item: (
            safe_number(item.get("cold_start_cost_tokens")),
            safe_number(item.get("burden_ratio")),
            safe_number(item.get("subagent_count")),
            item.get("session_time") or "",
            item.get("interval_index") or -1,
        ),
        reverse=True,
    )


def summarize_source(
    source: str,
    sessions: list[SessionRecord],
    intervals: list[dict[str, Any]],
    top_per_source: int,
    min_cost: int,
) -> dict[str, Any]:
    source_intervals = [item for item in intervals if item["source"] == source]
    suspicious = [
        item
        for item in source_intervals
        if safe_number(item.get("cold_start_cost_tokens")) >= min_cost
    ]
    suspicious = sort_suspicious(suspicious)[:top_per_source]

    total_cost = int(sum(safe_number(item.get("cold_start_cost_tokens")) for item in source_intervals))
    total_output = int(sum(safe_number(item.get("agent_output_tokens")) for item in source_intervals))

    return {
        "session_count": len(sessions),
        "interval_count": len(source_intervals),
        "total_cold_start_cost_tokens": total_cost,
        "total_agent_output_tokens": total_output,
        "max_cold_start_cost_tokens": int(
            max((safe_number(item.get("cold_start_cost_tokens")) for item in source_intervals), default=0)
        ),
        "max_burden_ratio": max((safe_number(item.get("burden_ratio")) for item in source_intervals), default=0),
        "sessions": [
            {
                "session_id": session.session_id,
                "session_time": (
                    session.session_time.isoformat().replace("+00:00", "Z")
                    if session.session_time
                    else None
                ),
                "transcript_path": str(session.transcript_path),
                "cwd": session.cwd,
            }
            for session in sorted(
                sessions,
                key=lambda item: item.session_time or datetime.min.replace(tzinfo=UTC),
                reverse=True,
            )
        ],
        "suspicious_intervals": suspicious,
    }


def build_report(args: argparse.Namespace) -> dict[str, Any]:
    project_path = str(Path(args.project_path).resolve())
    analyzer_project = Path(args.analyzer_project).resolve()
    cutoff = utc_now() - timedelta(days=args.days)

    claude_sessions = discover_claude_sessions(Path(args.claude_root), project_path, cutoff)
    codex_sessions = discover_codex_sessions(Path(args.codex_root), project_path, cutoff)
    all_sessions = claude_sessions + codex_sessions

    ensure_analyzer_build(analyzer_project)
    intervals, failures = build_interval_records(all_sessions, analyzer_project)
    intervals = sorted(
        intervals,
        key=lambda item: (
            item.get("source") or "",
            item.get("session_time") or "",
            item.get("interval_index") or -1,
        ),
        reverse=True,
    )
    source_breakdown = {
        "claude": summarize_source(
            "claude", claude_sessions, intervals, args.top_per_source, args.min_cost
        ),
        "codex": summarize_source(
            "codex", codex_sessions, intervals, args.top_per_source, args.min_cost
        ),
    }

    return {
        "generated_at": utc_now().isoformat().replace("+00:00", "Z"),
        "window_days": args.days,
        "window_start": cutoff.isoformat().replace("+00:00", "Z"),
        "project_path": project_path,
        "analyzer_failures": failures,
        "sources": source_breakdown,
        "intervals": intervals,
        "all_suspicious_intervals": {
            "claude": source_breakdown["claude"]["suspicious_intervals"],
            "codex": source_breakdown["codex"]["suspicious_intervals"],
        },
    }


def main() -> int:
    args = parse_args()
    report = build_report(args)

    output = json.dumps(report, ensure_ascii=False, indent=2)
    if args.output:
        output_path = Path(args.output).resolve()
        output_path.parent.mkdir(parents=True, exist_ok=True)
        output_path.write_text(output, encoding="utf-8")
        print(f"Wrote report to {output_path}", file=sys.stderr)

    sys.stdout.buffer.write(output.encode("utf-8"))
    sys.stdout.buffer.write(b"\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
