#!/usr/bin/env python3
"""Decides whether a commit on main still needs the tests. The workflow Main runs it. Standard library only.

  already-tested.py COMMIT

The tests are not needed when all of this holds:

  1. the commit merges one branch into main, and that branch already contained everything on main,
  2. so the commit has the same files as the head of the branch,
  3. the newest PR Verify run of a pull request on that head is green.

Anything else needs the tests: a direct push, a squash, files that differ, a run that is missing, red or not finished, and every
error. The answer is one line, and tests=yes or tests=no for the next job. The script itself never fails.
"""
import json
import os
import subprocess
import sys
import urllib.request

WORKFLOW = "pr-verify.yml"


def git(*arguments):
    return subprocess.run(["git", *arguments], check=True, capture_output=True, text=True).stdout.strip()


def runs(head):
    """The PR Verify runs of pull requests on a commit, as GitHub lists them."""
    url = (f"https://api.github.com/repos/{os.environ['GITHUB_REPOSITORY']}/actions/workflows/{WORKFLOW}/runs"
           f"?event=pull_request&head_sha={head}&per_page=100")
    request = urllib.request.Request(url, headers={
        "Accept": "application/vnd.github+json", "Authorization": "Bearer " + os.environ["GITHUB_TOKEN"], "User-Agent": "already-tested"})
    with urllib.request.urlopen(request, timeout=30) as answer:
        return json.load(answer)["workflow_runs"]


def decide(commit):
    """Whether the tests are needed, and why."""
    parents = git("rev-list", "--parents", "-n", "1", commit).split()[1:]
    if len(parents) != 2:
        return True, "it is not the merge of one branch"
    main, head = parents
    if git("merge-base", main, head) != main:
        return True, f"main had changes that {head[:8]} did not contain"
    if git("rev-parse", f"{commit}^{{tree}}") != git("rev-parse", f"{head}^{{tree}}"):
        return True, f"its files differ from those of {head[:8]}"
    found = [run for run in runs(head) if run["head_sha"] == head and run["event"] == "pull_request"]
    if not found:
        return True, f"no PR Verify run of a pull request on {head[:8]} was found"
    newest = max(found, key=lambda run: run["run_number"])
    if newest["status"] != "completed" or newest["conclusion"] != "success":
        return True, f"PR Verify on {head[:8]} is not green: {newest['html_url']}"
    return False, f"its files are those of {head[:8]}, which is green: {newest['html_url']}"


def main(commit):
    try:
        needed, why = decide(commit)
    except Exception as error:  # Whatever is unclear is tested.
        needed, why = True, f"the question could not be answered ({type(error).__name__})"
    notice = "::notice::" if "GITHUB_ACTIONS" in os.environ else ""
    print(f"{notice}{commit[:8]}: {'the tests run' if needed else 'the tests are skipped'}, because {why}")
    if "GITHUB_OUTPUT" in os.environ:
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as output:
            output.write(f"tests={'yes' if needed else 'no'}\n")


if __name__ == "__main__":
    main(sys.argv[1])
