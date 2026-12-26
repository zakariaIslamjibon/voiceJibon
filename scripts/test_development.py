"""Offline checks. No Codex, remote push or model credentials required."""

import importlib.util
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path
from unittest.mock import patch

spec = importlib.util.spec_from_file_location(
    "runner", Path(__file__).with_name("development.py")
)
dev = importlib.util.module_from_spec(spec)
spec.loader.exec_module(dev)


chat_spec = importlib.util.spec_from_file_location(
    "chat_session", Path(__file__).with_name("chat_session.py")
)
chat = importlib.util.module_from_spec(chat_spec)
chat_spec.loader.exec_module(chat)


class ChatChecks(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.session = chat.Session(Path(tmp.name))
        self.worker = [
            # Bypass the Windows venv launcher so the PID is the actual holder.
            sys._base_executable, "-I", "-B", "-c",
            ("import importlib.util,sys,pathlib;"
            "spec=importlib.util.spec_from_file_location('chat',sys.argv[1]);"
            "mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);"
            "mod.Session(pathlib.Path(sys.argv[2])).begin(1)"),
            str(Path(__file__).with_name("chat_session.py")), tmp.name,
        ]

    def start(self):
        child = subprocess.Popen(self.worker, stdout=subprocess.DEVNULL)
        self.addCleanup(self.close, child)
        for _ in range(150):
            if child.poll() is not None:
                self.fail("Lock holder exited early")
            if self.session.file.exists():
                saved = self.session.read()
                if saved.get("pid") == child.pid:
                    return child, saved["run"]
            time.sleep(0.05)
        self.fail("Missing session state")

    @staticmethod
    def close(child):
        if child.poll() is None:
            child.terminate()
        child.wait(timeout=8)

    def test_single_writer_interruption_and_continuity(self):
        first, owner = self.start()
        self.assertTrue(self.session.status()["lockHeld"])
        before = self.session.file.read_bytes()
        with self.assertRaises(chat.dev.Pause):
            self.session.begin(1)
        self.assertEqual(before, self.session.file.read_bytes())
        with self.assertRaises(chat.dev.Pause):
            self.session.update("stale", {"nextAction": "wrong"})
        self.session.update(owner, {"nextAction": "Test বাংলা", "pendingTests": ["export"]})
        self.close(first)
        self.assertEqual(self.session.status()["status"], "interrupted")
        with self.assertRaises(chat.dev.Pause):
            self.session.update(owner, {})
        second, other = self.start()
        self.assertNotEqual(owner, other)
        self.assertEqual(self.session.read()["nextAction"], "Test বাংলা")
        self.assertEqual(self.session.read()["pendingTests"], ["export"])
        with self.assertRaises(chat.dev.Pause):
            self.session.update(owner, {}, finish="ready")
        self.session.update(other, {}, finish="complete")
        self.assertEqual(second.wait(timeout=6), 0)
        self.assertFalse(self.session.status()["lockHeld"])
        with self.assertRaises(chat.dev.Pause):
            self.session.begin(1)

    def test_stop_is_sticky_and_invalid_updates_are_refused(self):
        child, owner = self.start()
        for invalid in [{"manualPause": False}, {"status": "ready"}, {"results": 1}]:
            with self.assertRaises(chat.dev.Pause):
                self.session.update(owner, invalid)
        self.session.stop.touch()
        self.assertEqual(child.wait(timeout=6), 0)
        self.assertTrue(self.session.status()["manualPause"])
        self.assertEqual(self.session.status()["status"], "paused")
        with self.assertRaises(chat.dev.Pause):
            self.session.begin(1)
        self.assertTrue(self.session.stop.exists())

    def test_time_budget_without_waiting(self):
        with patch.object(chat.time, "sleep", return_value=None), patch("builtins.print"):
            self.session.begin(1)
        self.assertEqual(self.session.read()["status"], "interrupted")
        self.assertFalse(self.session.status()["lockHeld"])
        with self.assertRaises(chat.dev.Pause):
            self.session.begin(26)


class RunnerChecks(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.r = dev.Runner(Path(tmp.name))
        self.tasks = dev.read(dev.ROOT / "TASKS.json")
        self.ledger = dev.read(dev.ROOT / "docs/FEATURE_PARITY_MATRIX.json")

    def test_voice_music_excludes_retired_tasks_and_protocol_fallback(self):
        self.tasks["scope"] = "voice-music"
        self.tasks["priorities"] = [
            {"id": "retired", "workflow": "VJ-13.02", "state": "ready", "after": []},
            {"id": "wanted", "workflow": "VJ-08.14", "state": "ready", "after": []},
        ]
        rows = dev.plan(self.tasks, self.ledger)
        self.assertEqual(rows[0]["id"], "wanted")
        active = {r["id"] for r in dev.product_rows(self.ledger)}
        self.assertTrue({"VJ-14.01", "VJ-19.18", "BD-05"} <= active)
        self.assertTrue({"VJ-13.02", "VJ-19.03", "VJ-15.01", "VJ-28.01"}.isdisjoint(active))
        self.assertTrue(all(r["workflow"] in active for r in rows))
        self.assertNotIn("BD-06", [r["workflow"] for r in rows])

    def test_scoped_review(self):
        first = self.tasks["priorities"][0]
        self.tasks["scope"] = first["id"]
        first.update(state="ready")
        self.assertEqual(dev.plan(self.tasks, self.ledger), [first])
        first.update(state="blocked", reason="Review")
        self.assertEqual(dev.plan(self.tasks, self.ledger), [])
        self.tasks["scope"] = "missing"
        with self.assertRaises(dev.Pause):
            dev.plan(self.tasks, self.ledger)

    def test_plan(self):
        self.tasks.pop("scope", None)
        rows = dev.plan(self.tasks, self.ledger)
        self.assertTrue(rows)
        self.assertEqual(len({t["id"] for t in rows}), len(rows))
        self.assertFalse(
            any(
                t["workflow"]
                in {
                    x["workflow"]
                    for x in self.tasks["priorities"]
                    if x["state"] == "blocked"
                }
                for t in rows
            )
        )

    def test_dependencies(self):
        self.tasks.pop("scope", None)
        a, b = self.tasks["priorities"][:2]
        a.update(state="ready", after=[])
        b.update(state="ready", after=[a["id"]])
        self.assertNotIn(b, dev.plan(self.tasks, self.ledger))
        a.update(state="done", evidence="fixture")
        self.assertIn(b, dev.plan(self.tasks, self.ledger))
        a["after"] = [b["id"]]
        with self.assertRaises(dev.Pause):
            dev.plan(self.tasks, self.ledger)

    def test_limits(self):
        for msg, reason in [
            ("HTTP 429", "usage limit"),
            ("usage_limit_reached", "usage limit"),
            ("sign in", "authentication"),
            ("approval required", "permission"),
            ("503", "transient"),
        ]:
            self.assertEqual(dev.classify(msg), reason)
        self.r.stop.touch()
        with self.assertRaisesRegex(dev.Pause, "stop requested"):
            self.r.guard()
        self.r.stop.unlink()
        with (
            patch.object(dev, "resource", return_value=(500, 6000)),
            self.assertRaisesRegex(dev.Pause, "low resources"),
        ):
            self.r.guard()

    def test_session(self):
        session = "00000000-0000-4000-8000-000000000001"
        cmd = dev.cli_args(session, self.r.folder)
        self.assertIn(session, cmd)
        self.assertNotIn("--last", cmd)
        self.assertLess(cmd.index("--sandbox"), cmd.index("resume"))
        self.assertNotIn("--no-subagents", cmd)
        self.assertIn("--no-subagents", dev.cli_args(None, self.r.folder))
        self.r.save(thread=session, task="example")
        self.assertEqual(dev.Runner(self.r.folder).s["thread"], session)

    def test_deadline_terminates_child(self):
        self.r.deadline = time.monotonic() + 0.5
        with self.assertRaisesRegex(dev.Pause, "time budget"):
            self.r.invoke([sys.executable, "-c", "import time;time.sleep(40)"])
        self.assertIsNone(self.r.s["child"])

    def test_exit_and_secrecy(self):
        self.r.save(phase="process")
        with self.assertRaisesRegex(dev.Pause, "check failed"):
            self.r.invoke(
                [sys.executable, "-c", "print('private-value');raise SystemExit(2)"]
            )
        for file in self.r.folder.iterdir():
            self.assertNotIn("private-value", file.read_text())

    def test_bad_sha(self):
        with self.assertRaisesRegex(dev.Pause, "reviewed HEAD"):
            self.r.publish("main")


if __name__ == "__main__":
    unittest.main()
