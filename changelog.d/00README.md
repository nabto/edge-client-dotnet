# changelog.d

Changelog entries for changes which have not been released yet.

A change which is worth mentioning to users of the library adds a file to this
directory in the same PR as the change itself. When a release is prepared, the
entries are merged into `CHANGELOG.md` and removed from this directory.

This way the changelog is written while the change is fresh, by the person who
made it, and two branches never conflict over the same lines in `CHANGELOG.md`.

The process and `build-scripts/changelog.py` are the same as in the Nabto Edge
Embedded SDK (`nabto-embedded-sdk`, `build-scripts/changelog.py` at 9f5a49f3,
copied unchanged).

## Writing an entry

Create `changelog.d/<some-descriptive-name>.md`. The name only has to be unique
and is not shown anywhere; name it after the change, e.g.
`fix-mdns-result-pinning.md` or `cancellation-tokens.md`.

The file contains one or more sections, written exactly as they should appear in
`CHANGELOG.md`:

```markdown
### Bug fixes
 * Fixed a crash in the mDNS scanner: the result pointer was written by the SDK
   to an address the garbage collector could move.
```

The valid sections are, in the order they appear in a released version:

 * `### Breaking changes` — users have to change their code.
 * `### Added` — new API, new options, new functionality.
 * `### Changed` — changed behaviour, deprecations, dependency upgrades.
 * `### Removed` — removed API or functionality.
 * `### Bug fixes` — fixes.
 * `### Security` — fixes with a security impact.

Sub-bullets are written as ` * * `, like in `CHANGELOG.md`. Within an entry file
the sections may come in any order; the release puts them in the order above.

A single entry may use several sections, which is the normal case for a change
that both adds something and breaks something:

```markdown
### Breaking changes
 * `ICoapRequest` and `ICoapResponse` are removed. Use `INabtoConnection.CoapAsync`.

### Added
 * `INabtoConnection.CoapAsync`, which returns an immutable `CoapResponse`.
```

Write the entry for someone upgrading the library: what changed for them, and
what they have to do about it. A breaking change says what to use instead. An
entry which only makes sense to us ("refactored `FutureImpl`") is better left
out.

## Making a release

The entries are folded into `CHANGELOG.md` by `build-scripts/changelog.py`, in
the pull request which prepares a release:

```
python3 build-scripts/changelog.py fold 0.12.0
```

`fold` reads every `changelog.d/*.md` except this `00README.md` and builds one
block headed `## [<version>] <YYYY-MM-DD>`, inserted above the previous
version's heading, and removes the entry files with `git rm`.

Pre-releases (`0.12.0-preview.1`) are not folded and get no block in
`CHANGELOG.md`; their release notes are the pending entries, as printed by
`python3 build-scripts/changelog.py notes --pending`.

The Changelog workflow runs `python3 build-scripts/changelog.py check` on pull
requests and pushes. It fails on an entry file with an unknown, duplicated or
empty section or with text outside a bullet, and on a `CHANGELOG.md` whose
version headings are malformed, repeated or not newest first.
