"""Hold the existing Windows development lock for one bounded desktop chat turn.

This helper runs no development agent, timer service or scheduler. The caller
keeps the begin process alive and checks ownership between actions.
"""

import argparse
import importlib.util
import json
import msvcrt
import os
import sys
import time
import uuid
from contextlib import contextmanager
from datetime import UTC, datetime, timedelta
from pathlib import Path

spec = importlib.util.spec_from_file_location("development", Path(__file__).with_name("development.py"))
dev = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dev)


@contextmanager
def exclusive(path):
    with path.open("a+b") as handle:
        handle.seek(0)
        try:
            msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
        except OSError as exc:
            raise dev.Pause("Another session holds the lock or it is unavailable.") from exc
        yield


def held(path):
    try:
        with exclusive(path):
            return False
    except dev.Pause:
        return True


class Session:
    def __init__(self, folder):
        self.folder = folder
        self.lock = folder / "lock"  # Same byte as development.py and Development-Status.ps1.
        self.owner = folder / "chat-owner"
        self.guard = folder / "chat-control"
        self.file = folder / "chat-recovery.json"
        self.stop = folder / "stop"

    def read(self):
        return dev.read(self.file) if self.file.exists() else {}

    def snapshot(self, state):
        raw = dev.git("status", "--porcelain=v1", "-z", "--no-renames", "--untracked-files=all")
        state.update(
            updated=datetime.now(UTC).isoformat(timespec="seconds"),
            manualPause=self.stop.exists(),
            head=dev.git("rev-parse", "HEAD"),
            modifiedFiles=[line.split(maxsplit=1)[1] for line in raw.split("\0") if line],
        )
        tmp = self.file.with_suffix(".tmp")
        tmp.write_text(json.dumps(state, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        os.replace(tmp, self.file)

    def status(self):
        state = self.read()
        running = held(self.lock)
        if state.get("status") == "running" and not (running and held(self.owner)):
            state["status"] = "interrupted"
        state.update(manualPause=self.stop.exists(), lockHeld=running)
        return state

    def begin(self, minutes):
        dev.check(1 <= minutes <= 25, "Invalid work budget")
        with exclusive(self.lock), exclusive(self.owner):
            with exclusive(self.guard):
                dev.check(not self.stop.exists(), "Manual stop requested")
                dev.check(not dev.Runner(self.folder).s.get("child"), "Check previous worker before resuming")
                state = self.read()
                dev.check(state.get("status") != "complete", "All authorized work is marked complete")
                started = datetime.now(UTC)
                deadline = time.monotonic() + minutes * 60
                owner = uuid.uuid4().hex
                state.update(
                    run=owner, pid=os.getpid(), previousStatus=state.get("status", "new"),
                    status="running", expires=(started + timedelta(minutes=minutes)).isoformat(),
                )
                for field in ("currentTask", "lastCompletedTask", "latestVerifiedCommit", "nextAction"):
                    state.setdefault(field, "")
                for field in ("pendingTests", "knownBlockers", "results"):
                    state.setdefault(field, [])
                self.snapshot(state)
            print(json.dumps(state), flush=True)
            # A bounded wait only. No background work, launch or retry on expiry.
            for _ in range(minutes * 60):
                if self.stop.exists() or time.monotonic() >= deadline:
                    break
                state = self.read()
                if state["run"] != owner or state["status"] != "running":
                    return
                time.sleep(1)
            with exclusive(self.guard):
                state = self.read()
                if state["run"] == owner and state["status"] == "running":
                    state["status"] = "paused" if self.stop.exists() else "interrupted"
                    self.snapshot(state)

    def update(self, owner, fields, finish=False, verify=False):
        with exclusive(self.guard):
            state = self.read()
            dev.check(owner and owner == state.get("run") and state["status"] == "running",
                      "Not the active chat session")
            dev.check(not self.stop.exists() and held(self.lock) and held(self.owner), "Paused or lock lost")
            dev.check(datetime.now(UTC) < datetime.fromisoformat(state["expires"]), "Time budget reached")
            allowed = {"currentTask", "lastCompletedTask", "nextAction", "pendingTests", "knownBlockers", "results"}
            dev.check(isinstance(fields, dict) and fields.keys() <= allowed, "Invalid checkpoint fields")
            for key, value in fields.items():
                if key in ("pendingTests", "knownBlockers", "results"):
                    dev.check(isinstance(value, list) and all(isinstance(v, str) for v in value), "Expected a list of strings")
                else:
                    dev.check(isinstance(value, str), "Expected text")
            if verify:
                commit = dev.git("rev-parse", "HEAD")
                dev.check(dev.git("remote", "get-url", "origin") == dev.OFFICIAL
                          and dev.git("branch", "--show-current") == "main"
                          and dev.git("rev-parse", "origin/main") == commit,
                          "Verify official main before recording a synchronized commit")
                state["latestVerifiedCommit"] = commit
            state.update(fields)
            if finish:
                dev.check(finish in ("ready", "blocked", "complete"), "Unknown status")
                state["status"] = finish
            if fields or verify or finish:
                self.snapshot(state)
            return state


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("action", choices=["begin", "status", "check", "record", "finish"])
    parser.add_argument("--run")
    parser.add_argument("--minutes", type=int, default=24)
    parser.add_argument("--status", choices=["ready", "blocked", "complete"], default="ready")
    parser.add_argument("--verified", action="store_true")
    args = parser.parse_args()
    folder = dev.project_folder()
    folder.mkdir(exist_ok=True, parents=True)
    session = Session(folder)
    if args.action == "begin":
        session.begin(args.minutes)
        return
    if args.action == "status":
        result = session.status()
    else:
        fields = {}
        if args.action in ("record", "finish"):
            fields = json.loads(sys.stdin.buffer.read().decode("utf-8-sig").strip() or "{}")
        result = session.update(args.run, fields, args.status if args.action == "finish" else False, args.verified)
    print(json.dumps(result))


if __name__ == "__main__":
    try:
        main()
    except (dev.Pause, OSError, ValueError) as exc:
        print(str(exc), file=sys.stderr)
        sys.exit(2)
