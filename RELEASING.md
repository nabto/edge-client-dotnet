# Releasing

A release is a `vX.Y.Z` tag and a GitHub release with the release notes. Nothing
is published to NuGet: users check out the tag (see "Using the library" in the
README). [BRANCHES.md](BRANCHES.md) lists the versions and their support.

Versions are `X.Y.Z`, and previews `X.Y.Z-preview.N`. While the major version is
0, a minor version (0.12 → 0.13) can have breaking changes and a patch version
(0.12.0 → 0.12.1) has only fixes.

| Branch | What is released from it |
|---|---|
| `main` | Previews of the next minor version |
| `releases/X.Y` | X.Y.0 and its patch releases, and previews of X.Y |

The Release workflow (`.github/workflows/release.yml`, run from the Actions tab
with "Run workflow") checks, tests and prepares a release. Run it on the branch
the release is made from, with the version. It refuses a release if:

 * the version is not `X.Y.Z` or `X.Y.Z-preview.N`,
 * the branch is not `releases/X.Y` (or `main`, for a preview),
 * the tag exists,
 * `CHANGELOG.md` has no block for the version, or `changelog.d/` still has
   entries (for a preview: if `CHANGELOG.md` has a block for it),
 * a native library does not match `native_libraries/sdk.json`, or
 * a CI workflow did not pass on the commit (dotnet package, Consumer app,
   Changelog and Native libraries).

Then it runs the tests and the consumer app builds again. With "Only check and
test" (the default) it stops there. Without it, the Release job waits for
approval in the `release` environment and prints the command which creates the
tag and the GitHub release, in the run's summary.

The tags of this repository are protected, so a maintainer runs that command.
When the Release App (sc-5361) is installed, the Release job will create the
release itself.

`build-scripts/release.py check <version> --branch <branch> --sha <sha>` runs
the same checks locally.

## A minor release (X.Y.0)

1. Create `releases/X.Y` from `main` and push it.
2. In a PR to `releases/X.Y`:
   * `python3 build-scripts/changelog.py fold X.Y.0`, which builds the
     `CHANGELOG.md` block from `changelog.d/` and removes the entries. Read the
     block as a user would.
   * Update `BRANCHES.md`.
3. When the PR is merged and CI passed on the merge, run the Release workflow
   on `releases/X.Y` with version `X.Y.0`, first as a dry run, then without.
4. Approve the Release job, and have a maintainer run the command it prints.
5. In a PR to `main`, bring the block over and remove the released entries:
   `python3 build-scripts/changelog.py import origin/releases/X.Y X.Y.0`, and
   the same `BRANCHES.md` update.

## A patch release (X.Y.Z)

1. Fix the bug on `main` first, with a `changelog.d/` entry, unless it doesn't
   exist there.
2. Cherry-pick the fix and its entry to `releases/X.Y` in a PR.
3. Fold, release and import as for a minor release, with version `X.Y.Z`. The
   import of a patch release leaves the entries on `main`, because someone
   upgrading from X.Y to the next minor version needs them there too.

## A preview (X.Y.Z-preview.N)

Previews get no `CHANGELOG.md` block; their release notes are the pending
entries in `changelog.d/` (`changelog.py notes --pending`).

1. Run the Release workflow on `main` (or `releases/X.Y`) with version
   `X.Y.0-preview.N`, first as a dry run, then without.
2. Approve the Release job, and have a maintainer run the command it prints.
   It creates a GitHub prerelease.

## Setup

The `release` environment is created by the first run of the Release
workflow. A repository admin makes it require approval: Settings, Environments,
`release`, "Required reviewers". Protecting `releases/**` like `main` (pull
requests, passing CI) keeps unreviewed changes out of releases.
