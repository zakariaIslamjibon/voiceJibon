"""Offline checks. No Codex, remote push or model credentials required."""

import importlib.util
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


class RunnerChecks(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.r = dev.Runner(Path(tmp.name))
        self.tasks = dev.read(dev.ROOT / "TASKS.json")
        self.ledger = dev.read(dev.ROOT / "docs/FEATURE_PARITY_MATRIX.json")

    def test_plan(self):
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
