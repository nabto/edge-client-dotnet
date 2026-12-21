#!/usr/bin/env python3
"""Tests of release.py. Run: python3 build-scripts/test_release.py -v"""

import os
import shutil
import subprocess
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import release  # noqa: E402

SHA = "0123456789abcdef0123456789abcdef01234567"


def run_(path, created="2026-12-21T10:00:00Z", status="completed", conclusion="success", event="push", attempt=1):
    return {"path": path, "created_at": created, "status": status, "conclusion": conclusion, "event": event,
            "run_attempt": attempt, "html_url": "https://example.com/" + path}


def all_passed():
    return [run_(p) for p in release.REQUIRED_WORKFLOWS]


class VersionTest(unittest.TestCase):
    def test_valid(self):
        self.assertEqual((0, 12, 0, None), release.parse_version("0.12.0"))
        self.assertEqual((0, 12, 0, 1), release.parse_version("0.12.0-preview.1"))
        self.assertEqual((1, 0, 10, None), release.parse_version("1.0.10"))

    def test_invalid(self):
        for v in ["0.12", "v0.12.0", "0.12.0-rc.1", "0.12.0-preview.0", "0.12.0-preview", "01.2.3", "0.12.0 ", ""]:
            with self.subTest(v), self.assertRaises(release.Error):
                release.parse_version(v)


class BranchTest(unittest.TestCase):
    def test_release_from_its_branch(self):
        self.assertEqual([], release.check_branch("0.12.0", "releases/0.12"))
        self.assertEqual([], release.check_branch("0.12.3", "releases/0.12"))

    def test_release_not_from_main_or_another_branch(self):
        self.assertTrue(release.check_branch("0.12.0", "main"))
        self.assertTrue(release.check_branch("0.12.0", "releases/0.11"))
        self.assertTrue(release.check_branch("0.12.0", "releases/0.12-fix"))

    def test_preview_from_main_or_its_branch(self):
        self.assertEqual([], release.check_branch("0.12.0-preview.1", "main"))
        self.assertEqual([], release.check_branch("0.12.0-preview.2", "releases/0.12"))
        self.assertTrue(release.check_branch("0.12.0-preview.1", "releases/0.11"))


class TagTest(unittest.TestCase):
    def test_existing_tag(self):
        self.assertTrue(release.check_tag("0.11.0", {"v0.11.0", "v0.10.0"}))
        self.assertEqual([], release.check_tag("0.12.0", {"v0.11.0", "v0.12.0-preview.1"}))


class CiTest(unittest.TestCase):
    def test_all_passed(self):
        self.assertEqual([], release.check_ci(SHA, all_passed()))

    def test_missing_workflow(self):
        errors = release.check_ci(SHA, all_passed()[1:])
        self.assertEqual(1, len(errors))
        self.assertIn("has not run", errors[0])

    def test_failed_workflow(self):
        runs = all_passed()
        runs[0]["conclusion"] = "failure"
        self.assertIn("did not pass", release.check_ci(SHA, runs)[0])

    def test_running_workflow(self):
        runs = all_passed()
        runs[0].update(status="in_progress", conclusion=None)
        self.assertIn("still running", release.check_ci(SHA, runs)[0])

    def test_latest_run_counts(self):
        path = release.REQUIRED_WORKFLOWS[0]
        rerun = all_passed()
        rerun[0] = run_(path, conclusion="failure")
        rerun.append(run_(path, attempt=2))
        self.assertEqual([], release.check_ci(SHA, rerun))
        newer_failure = all_passed() + [run_(path, created="2026-12-21T11:00:00Z", conclusion="failure")]
        self.assertTrue(release.check_ci(SHA, newer_failure))

    def test_pull_request_runs_do_not_count(self):
        runs = [run_(p, event="pull_request") for p in release.REQUIRED_WORKFLOWS]
        self.assertEqual(len(release.REQUIRED_WORKFLOWS), len(release.check_ci(SHA, runs)))


class LatestTest(unittest.TestCase):
    def test_latest(self):
        tags = {"v0.11.0", "v0.12.0-preview.1", "v0.9.0"}
        self.assertTrue(release.is_latest("0.12.0", tags))
        self.assertFalse(release.is_latest("0.11.1", tags | {"v0.12.0"}))
        self.assertFalse(release.is_latest("0.13.0-preview.1", tags))
        self.assertTrue(release.is_latest("0.12.1", tags | {"v0.12.0", "not-a-version"}))

    def test_command(self):
        command = release.release_command("0.12.0-preview.1", SHA, "notes.md", set())
        self.assertIn("--prerelease", command)
        self.assertIn("--target " + SHA, command)
        self.assertIn("--latest=false", release.release_command("0.11.1", SHA, "notes.md", {"v0.12.0"}))


class ChangelogTest(unittest.TestCase):
    """check_changelog and notes against a repository with this changelog.py."""

    def setUp(self):
        self.repo = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.repo)
        os.makedirs(os.path.join(self.repo, "build-scripts"))
        os.makedirs(os.path.join(self.repo, "changelog.d"))
        shutil.copy(os.path.join(release.REPO_DIR, "build-scripts", "changelog.py"),
                    os.path.join(self.repo, "build-scripts"))
        self.write("changelog.d/00README.md", "# changelog.d\n")
        self.write("CHANGELOG.md", "# Changelog\n\n## [0.11.0] - 2026-12-11\n\n### Added\n\n* Something.\n")
        for args in (["init", "-q"], ["add", "-A"], ["-c", "user.name=t", "-c", "user.email=t@t", "commit", "-qm", "x"]):
            subprocess.run(["git"] + args, cwd=self.repo, check=True)

    def write(self, path, text):
        with open(os.path.join(self.repo, path), "w") as f:
            f.write(text)

    def fold(self, version):
        p = release.changelog("fold", version, "--date", "2026-12-22", repo=self.repo)
        self.assertEqual(0, p.returncode, p.stderr)

    def test_release_needs_a_block(self):
        errors = release.check_changelog("0.12.0", repo=self.repo)
        self.assertIn("no block for 0.12.0", errors[0])

    def test_release_with_leftover_entries(self):
        self.write("changelog.d/a.md", "### Added\n * A.\n")
        self.fold("0.12.0")
        self.write("changelog.d/b.md", "### Added\n * B.\n")
        errors = release.check_changelog("0.12.0", repo=self.repo)
        self.assertEqual(1, len(errors))
        self.assertIn("b.md", errors[0])

    def test_folded_release(self):
        self.write("changelog.d/a.md", "### Added\n * A.\n")
        self.fold("0.12.0")
        self.assertEqual([], release.check_changelog("0.12.0", repo=self.repo))
        self.assertIn(" * A.", release.notes("0.12.0", repo=self.repo))

    def test_preview_notes_are_the_pending_entries(self):
        self.write("changelog.d/a.md", "### Added\n * A.\n")
        self.assertEqual([], release.check_changelog("0.12.0-preview.1", repo=self.repo))
        self.assertIn(" * A.", release.notes("0.12.0-preview.1", repo=self.repo))

    def test_invalid_entry(self):
        self.write("changelog.d/a.md", "### Nonsense\n * A.\n")
        errors = release.check_changelog("0.12.0-preview.1", repo=self.repo)
        self.assertIn("changelog.py check failed", errors[0])


if __name__ == "__main__":
    unittest.main()
