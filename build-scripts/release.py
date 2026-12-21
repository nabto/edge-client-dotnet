#!/usr/bin/env python3
"""Checks and release notes for a release, see RELEASING.md.

  release.py check <version> --branch <branch> --sha <sha> [--skip-ci]
  release.py notes <version>
  release.py command <version> --sha <sha> --notes-file <file>

`check` refuses a release which is not ready: a malformed version, the wrong
branch, an existing tag, a missing CHANGELOG.md block or leftover changelog.d/
entries, a native library which doesn't match its manifest, or a commit whose
CI didn't pass. It prints every problem, not just the first.

`notes` prints the release notes: the CHANGELOG.md block of a release, or the
pending changelog.d/ entries of a preview.

`command` prints the `gh release create` command which creates the release.
"""

import argparse
import json
import os
import re
import subprocess
import sys

REPO_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GITHUB_REPO = "nabto/edge-client-dotnet"

# The workflows which must have passed on the commit. All of them run on every push.
REQUIRED_WORKFLOWS = [
    ".github/workflows/build_and_test.yml",
    ".github/workflows/consumer_app.yml",
    ".github/workflows/changelog.yml",
    ".github/workflows/native_libraries.yml",
]

VERSION = re.compile(r"^(\d+)\.(\d+)\.(\d+)(?:-preview\.([1-9]\d*))?$")


class Error(Exception):
    pass


def parse_version(version):
    m = VERSION.match(version)
    if not m or any(len(p) > 1 and p.startswith("0") for p in m.groups()[:3]):
        raise Error("'%s' is not a version: use X.Y.Z or X.Y.Z-preview.N, e.g. 0.12.0 or 0.12.0-preview.1"
                    % version)
    major, minor, patch, preview = m.groups()
    return int(major), int(minor), int(patch), int(preview) if preview else None


def is_preview(version):
    return parse_version(version)[3] is not None


def release_branch(version):
    major, minor, _, _ = parse_version(version)
    return "releases/%d.%d" % (major, minor)


def run(args, cwd=REPO_DIR, check=True):
    p = subprocess.run(args, cwd=cwd, capture_output=True, text=True)
    if check and p.returncode != 0:
        raise Error("%s failed: %s" % (" ".join(args), (p.stderr or p.stdout).strip()))
    return p


def changelog(*args, repo=REPO_DIR):
    return run([sys.executable, os.path.join(repo, "build-scripts", "changelog.py"), "--repo", repo] + list(args),
               cwd=repo, check=False)


def check_branch(version, branch):
    """A release is made from its releases/X.Y branch; a preview also from main."""
    expected = release_branch(version)
    if branch == expected or (is_preview(version) and branch == "main"):
        return []
    if is_preview(version):
        return ["%s is released from main or %s, not %s" % (version, expected, branch)]
    return ["%s is released from %s, not %s" % (version, expected, branch)]


def remote_tags(repo=REPO_DIR):
    out = run(["git", "ls-remote", "--tags", "origin"], cwd=repo).stdout
    return {line.split("refs/tags/", 1)[1].removesuffix("^{}") for line in out.splitlines() if "refs/tags/" in line}


def check_tag(version, tags):
    tag = "v" + version
    if tag in tags:
        return ["the tag %s exists already" % tag]
    return []


def check_changelog(version, repo=REPO_DIR):
    errors = []
    p = changelog("check", repo=repo)
    if p.returncode != 0:
        errors.append("changelog.py check failed:\n%s" % p.stderr.strip())
    if is_preview(version):
        if changelog("notes", version, repo=repo).returncode == 0:
            errors.append("CHANGELOG.md has a block for %s, but previews get none" % version)
        return errors
    if changelog("notes", version, repo=repo).returncode != 0:
        errors.append("CHANGELOG.md has no block for %s: run 'build-scripts/changelog.py fold %s' in a PR first"
                      % (version, version))
    left = sorted(f for f in os.listdir(os.path.join(repo, "changelog.d"))
                  if f.endswith(".md") and f != "00README.md")
    if left:
        errors.append("changelog.d/ still has entries which are not in CHANGELOG.md: %s" % ", ".join(left))
    return errors


def check_native_libraries(repo=REPO_DIR):
    p = run([sys.executable, os.path.join(repo, "build-scripts", "update_sdk.py"), "check"], cwd=repo, check=False)
    if p.returncode != 0:
        return ["update_sdk.py check failed:\n%s" % (p.stderr or p.stdout).strip()]
    return []


def workflow_runs(sha):
    """The workflow runs of a commit, from the GitHub API (needs gh and GH_TOKEN)."""
    out = run(["gh", "api", "--paginate", "--jq", ".workflow_runs[]",
               "repos/%s/actions/runs?head_sha=%s&per_page=100" % (GITHUB_REPO, sha)]).stdout
    return [json.loads(line) for line in out.splitlines() if line.strip()]


def check_ci(sha, runs):
    """Each required workflow's latest push run on the commit passed."""
    errors = []
    for path in REQUIRED_WORKFLOWS:
        mine = [r for r in runs if r.get("path") == path and r.get("event") == "push"]
        if not mine:
            errors.append("%s has not run on %s" % (path, sha))
            continue
        latest = max(mine, key=lambda r: (r["created_at"], r.get("run_attempt", 1)))
        if latest["status"] != "completed":
            errors.append("%s is still running on %s: %s" % (path, sha, latest["html_url"]))
        elif latest["conclusion"] != "success":
            errors.append("%s did not pass on %s (%s): %s" % (path, sha, latest["conclusion"], latest["html_url"]))
    return errors


def head_sha(repo=REPO_DIR):
    return run(["git", "rev-parse", "HEAD"], cwd=repo).stdout.strip()


def cmd_check(args):
    try:
        parse_version(args.version)
    except Error as e:
        return [str(e)]
    errors = check_branch(args.version, args.branch)
    if head_sha() != args.sha:
        errors.append("the work tree is at %s, not %s" % (head_sha(), args.sha))
    errors += check_tag(args.version, remote_tags())
    errors += check_changelog(args.version)
    errors += check_native_libraries()
    if not args.skip_ci:
        errors += check_ci(args.sha, workflow_runs(args.sha))
    return errors


def notes(version, repo=REPO_DIR):
    p = changelog("notes", "--pending" if is_preview(version) else version, repo=repo)
    if p.returncode != 0:
        raise Error(p.stderr.strip())
    return p.stdout


def is_latest(version, tags):
    """A release is the latest unless a newer release (not preview) exists, e.g. a patch of an older minor."""
    if is_preview(version):
        return False
    released = []
    for tag in tags:
        try:
            v = parse_version(tag.removeprefix("v"))
        except Error:
            continue
        if v[3] is None:
            released.append(v[:3])
    return all(v < parse_version(version)[:3] for v in released)


def release_command(version, sha, notes_file, tags):
    tag = "v" + version
    args = ["gh", "release", "create", tag, "--repo", GITHUB_REPO, "--target", sha,
            "--title", tag, "--notes-file", notes_file]
    if is_preview(version):
        args.append("--prerelease")
    else:
        args.append("--latest" if is_latest(version, tags) else "--latest=false")
    return " ".join(args)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Checks and release notes for a release, see RELEASING.md.")
    sub = parser.add_subparsers(dest="command", required=True)

    p = sub.add_parser("check", help="refuse a release which is not ready")
    p.add_argument("version")
    p.add_argument("--branch", required=True)
    p.add_argument("--sha", required=True)
    p.add_argument("--skip-ci", action="store_true", help="don't check the commit's CI runs (for local use)")

    p = sub.add_parser("notes", help="print the release notes")
    p.add_argument("version")

    p = sub.add_parser("command", help="print the command which creates the release")
    p.add_argument("version")
    p.add_argument("--sha", required=True)
    p.add_argument("--notes-file", required=True)

    args = parser.parse_args(argv)
    try:
        if args.command == "check":
            errors = cmd_check(args)
            for e in errors:
                print("release.py: %s" % e, file=sys.stderr)
            if errors:
                return 1
            print("%s can be released from %s at %s" % (args.version, args.branch, args.sha))
        elif args.command == "notes":
            sys.stdout.write(notes(args.version))
        elif args.command == "command":
            parse_version(args.version)
            print(release_command(args.version, args.sha, args.notes_file, remote_tags()))
        return 0
    except Error as e:
        print("release.py: error: %s" % e, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
