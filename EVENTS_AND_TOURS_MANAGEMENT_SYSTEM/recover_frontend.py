import json
import re
import shutil
import sys
from pathlib import Path


LOG = Path(r"C:\Users\Keketso Six\.codex\sessions\2026\08\03\rollout-2026-08-03T07-16-39-019fc60d-77ff-7600-aeb6-6902540408ac.jsonl")
OUT = Path(r"C:\Users\Keketso Six\AppData\Local\Temp\legacy-frontend-recovered-20260815")
MARKER = "LegacySummitFrontend\\Updates\\"
HUNK = re.compile(r"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@")


def equivalent(left: str, right: str) -> bool:
    def normalize(value: str) -> str:
        normalized = re.sub(r"\?v=[^\"']+", "", value)
        return normalized.replace("Legacy Summit |", "Scenery Events and Tours |")

    return normalize(left) == normalize(right)


def apply_unified_diff(source: str, diff: str, name: str) -> str:
    old = source.splitlines()
    patch_lines = diff.splitlines()
    result: list[str] = []
    old_cursor = 0
    index = 0

    while index < len(patch_lines):
        match = HUNK.match(patch_lines[index])
        if not match:
            index += 1
            continue

        old_start = int(match.group(1)) - 1
        if old_start < old_cursor:
            raise RuntimeError(f"Overlapping patch hunk for {name}")
        result.extend(old[old_cursor:old_start])
        old_cursor = old_start
        index += 1

        while index < len(patch_lines) and not HUNK.match(patch_lines[index]):
            line = patch_lines[index]
            index += 1
            if line == r"\ No newline at end of file":
                continue
            if not line:
                raise RuntimeError(f"Malformed patch line for {name}")

            prefix, text = line[0], line[1:]
            if prefix == " ":
                if text == "" and old_cursor == len(old):
                    continue
                if old_cursor >= len(old) or not equivalent(old[old_cursor], text):
                    actual = old[old_cursor] if old_cursor < len(old) else "<end of file>"
                    raise RuntimeError(f"Context mismatch for {name} at line {old_cursor + 1}: expected {text!r}, actual {actual!r}")
                result.append(old[old_cursor])
                old_cursor += 1
            elif prefix == "-":
                if old_cursor >= len(old) or not equivalent(old[old_cursor], text):
                    actual = old[old_cursor] if old_cursor < len(old) else "<end of file>"
                    raise RuntimeError(f"Removal mismatch for {name} at line {old_cursor + 1}: expected {text!r}, actual {actual!r}")
                old_cursor += 1
            elif prefix == "+":
                result.append(text)
            else:
                raise RuntimeError(f"Unknown patch prefix {prefix!r} for {name}")

    result.extend(old[old_cursor:])
    return "\n".join(result) + "\n"


def main() -> int:
    if OUT.exists():
        if OUT.parent != Path(r"C:\Users\Keketso Six\AppData\Local\Temp") or OUT.name != "legacy-frontend-recovered-20260815":
            raise RuntimeError(f"Unsafe recovery output: {OUT}")
        shutil.rmtree(OUT)
    OUT.mkdir(parents=True, exist_ok=True)
    applied = 0
    skipped = 0
    errors: list[str] = []

    with LOG.open("r", encoding="utf-8") as stream:
        for raw in stream:
            try:
                row = json.loads(raw)
            except json.JSONDecodeError:
                continue
            if row.get("type") != "event_msg" or row.get("payload", {}).get("type") != "patch_apply_end":
                continue

            changes = row.get("payload", {}).get("changes") or {}
            for original_path, change in changes.items():
                normalized = original_path.replace("/", "\\")
                if MARKER not in normalized:
                    continue
                relative = normalized.split(MARKER, 1)[1]
                target = OUT.joinpath(*relative.split("\\"))
                change_type = change.get("type")

                try:
                    if change_type == "add":
                        target.parent.mkdir(parents=True, exist_ok=True)
                        target.write_text(change.get("content", ""), encoding="utf-8", newline="\n")
                        applied += 1
                    elif change_type == "delete":
                        if target.exists():
                            target.unlink()
                        applied += 1
                    elif change_type == "update":
                        if not target.exists():
                            skipped += 1
                            continue
                        updated = apply_unified_diff(
                            target.read_text(encoding="utf-8"),
                            change.get("unified_diff", ""),
                            relative,
                        )
                        target.write_text(updated, encoding="utf-8", newline="\n")
                        applied += 1
                except Exception as exc:
                    errors.append(f"{row.get('timestamp')} {relative}: {exc}")

    files = sorted(path for path in OUT.rglob("*") if path.is_file())
    print(f"RECOVERY={OUT}")
    print(f"FILES={len(files)} APPLIED={applied} SKIPPED_PRE_BASE={skipped} ERRORS={len(errors)}")
    for path in files:
        print(f"{path.relative_to(OUT)}|{path.stat().st_size}")
    for error in errors:
        print(f"ERROR:{error}", file=sys.stderr)
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
