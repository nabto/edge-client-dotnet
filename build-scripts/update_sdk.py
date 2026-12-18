#!/usr/bin/env python3
#
# The Nabto Edge Client SDK libraries are committed in native_libraries/, pinned
# to a tag of the public nabto-client-sdk-releases repository by the manifest
# native_libraries/sdk.json, which has the tag's version and the SHA-256 of each
# file.
#
#   update_sdk.py update <tag>
#       Copy the libraries of <tag> (e.g. v5.16.1) into
#       native_libraries/runtimes/<rid>/native/ and rewrite the manifest.
#       Updating the SDK is running this and committing the result; the export
#       parity test then shows functions or error codes that were added or
#       removed.
#   update_sdk.py check
#       Check that the committed files are exactly those of the manifest.
#
# Only the python standard library is used.

import argparse
import hashlib
import json
import os
import shutil
import sys
import tempfile
import urllib.request

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "native_libraries"))
RUNTIMES = os.path.join(ROOT, "runtimes")
MANIFEST = os.path.join(ROOT, "sdk.json")
RELEASES = "https://raw.githubusercontent.com/nabto/nabto-client-sdk-releases"

# .NET runtime identifier -> the library in nabto-client-sdk-releases. 32-bit
# Windows is left out: its DLL exports decorated __stdcall names, which the
# bindings can't bind. macOS has one universal library for x64 and arm64.
LIBRARIES = {
    "linux-x64": "lib/linux-x86_64/libnabto_client.so",
    "linux-arm64": "lib/linux-aarch64/libnabto_client.so",
    "linux-arm": "lib/linux-armhf/libnabto_client.so",
    "osx": "lib/macos-universal/libnabto_client.dylib",
    "win-x64": "lib/windows-x86_64/nabto_client.dll",
}

# Other files of the release which are committed next to the manifest.
OTHER_FILES = ["third-party-licenses.md"]


def manifest_path(name):
    """The path of a manifest entry: <rid>/<file> for a library, else the file name."""
    rid, _, file_name = name.partition("/")
    if file_name:
        return os.path.join(RUNTIMES, rid, "native", file_name)
    return os.path.join(ROOT, name)


def sha256(path):
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()


def update(tag):
    if not tag.startswith("v"):
        sys.exit(f"update_sdk.py: expected a tag like v5.16.1, got {tag}")
    files = {}
    downloads = {f"{rid}/{os.path.basename(src)}": src for rid, src in LIBRARIES.items()}
    downloads.update({name: name for name in OTHER_FILES})
    with tempfile.TemporaryDirectory() as tmp:
        for name, src in downloads.items():
            url = f"{RELEASES}/{tag}/{src}"
            print(f"Downloading {url}")
            tmp_path = os.path.join(tmp, name.replace("/", "_"))
            urllib.request.urlretrieve(url, tmp_path)
            files[name] = tmp_path
        # Only touch the committed files when every download succeeded.
        if os.path.isdir(RUNTIMES):
            for dirpath, _, file_names in os.walk(RUNTIMES):
                for file_name in file_names:
                    os.remove(os.path.join(dirpath, file_name))
        for name, tmp_path in files.items():
            path = manifest_path(name)
            os.makedirs(os.path.dirname(path), exist_ok=True)
            shutil.move(tmp_path, path)
    manifest = {
        "version": tag[1:],
        "files": {name: sha256(manifest_path(name)) for name in sorted(files)},
    }
    with open(MANIFEST, "w", newline="\n") as f:
        json.dump(manifest, f, indent=2)
        f.write("\n")
    print(f"Updated native_libraries to {tag}.")


def check():
    with open(MANIFEST) as f:
        manifest = json.load(f)
    errors = []
    expected = set()
    for name, digest in manifest["files"].items():
        path = manifest_path(name)
        expected.add(os.path.normpath(path))
        if not os.path.isfile(path):
            errors.append(f"{name}: missing")
        elif sha256(path) != digest:
            errors.append(f"{name}: SHA-256 differs from the manifest")
    for dirpath, _, file_names in os.walk(RUNTIMES):
        for file_name in file_names:
            path = os.path.normpath(os.path.join(dirpath, file_name))
            if path not in expected:
                errors.append(f"{os.path.relpath(path, ROOT)}: not in the manifest")
    if errors:
        for e in errors:
            print(f"update_sdk.py check: {e}", file=sys.stderr)
        sys.exit(1)
    print(f"{len(manifest['files'])} files match the manifest of SDK {manifest['version']}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    p = sub.add_parser("update")
    p.add_argument("tag")
    sub.add_parser("check")
    args = parser.parse_args()
    if args.command == "update":
        update(args.tag)
    else:
        check()


if __name__ == "__main__":
    main()
