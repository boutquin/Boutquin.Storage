"""The two decisions about hosted runs: may the tests on main be skipped, and may a commit be published."""
import contextlib
import importlib.util
import io
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

ENG = Path(__file__).resolve().parents[1]


def load(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), ENG / f"{name}.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


TESTED = load("already-tested")


class AlreadyTestedTests(unittest.TestCase):
    """Real commits in a repository of the test, and a list of runs as GitHub gives it."""

    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.folder = Path(temporary.name)
        self.git("init", "-q", "-b", "main")
        self.commit("first")

    def git(self, *arguments):
        return subprocess.run(["git", "-C", str(self.folder), "-c", "user.name=test", "-c", "user.email=test@example.org", *arguments],
                              check=True, capture_output=True, text=True).stdout.strip()

    def commit(self, name):
        (self.folder / name).write_text(name, encoding="utf-8")
        self.git("add", name)
        self.git("commit", "-q", "-m", name)
        return self.git("rev-parse", "HEAD")

    def merge(self):
        self.git("checkout", "-q", "main")
        self.git("merge", "-q", "--no-ff", "-m", "merge", "work")
        return self.git("rev-parse", "HEAD")

    def answer(self, commit, *found):
        runs = [{"head_sha": sha, "event": "pull_request", "run_number": number, "status": status, "conclusion": conclusion, "html_url": "url"}
                for number, (sha, status, conclusion) in enumerate(found)]
        with patch.object(TESTED, "git", side_effect=self.git), patch.object(TESTED, "runs", return_value=runs):
            return TESTED.decide(commit)

    def test_only_a_merge_with_the_files_of_a_green_head_is_not_tested_again(self):
        self.git("checkout", "-q", "-b", "work")
        head = self.commit("change")
        merged = self.merge()
        green, red, running = (head, "completed", "success"), (head, "completed", "failure"), (head, "in_progress", None)
        self.assertFalse(self.answer(merged, green)[0])
        self.assertFalse(self.answer(merged, red, green)[0])
        for found, why in (((), "was found"), ((red,), "not green"), ((running,), "not green"), ((green, red), "not green"),
                           (((head, "completed", "cancelled"),), "not green"), (((merged, "completed", "success"),), "was found")):
            needed, reason = self.answer(merged, *found)
            self.assertTrue(needed)
            self.assertIn(why, reason)

    def test_a_direct_push_a_squash_and_other_files_are_tested(self):
        direct = self.commit("direct")
        self.assertIn("not the merge", self.answer(direct, (direct, "completed", "success"))[1])
        self.git("checkout", "-q", "-b", "work")
        head = self.commit("change")
        green = (head, "completed", "success")
        # The merge itself adds a file.
        self.git("checkout", "-q", "main")
        self.git("merge", "-q", "--no-ff", "--no-commit", "work")
        merged = self.commit("added in the merge")
        self.assertIn("files differ", self.answer(merged, green)[1])
        # Main moved after the branch was cut.
        self.git("reset", "-q", "--hard", direct)
        self.commit("meanwhile")
        self.assertIn("main had changes", self.answer(self.merge(), green)[1])
        self.git("reset", "-q", "--hard", direct)
        self.git("merge", "-q", "--squash", "work")
        self.git("commit", "-q", "-m", "squash")
        self.assertIn("not the merge", self.answer(self.git("rev-parse", "HEAD"), green)[1])

    def test_an_error_means_that_the_tests_run(self):
        output = self.folder / "output"
        for problem in (OSError("no network"), KeyError("workflow_runs")):
            with patch.object(TESTED, "decide", side_effect=problem), patch.dict("os.environ", {"GITHUB_OUTPUT": str(output)}), \
                    contextlib.redirect_stdout(io.StringIO()) as printed:
                TESTED.main("0" * 40)
            self.assertIn("could not be answered", printed.getvalue())
        self.assertEqual("tests=yes\n" * 2, output.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
