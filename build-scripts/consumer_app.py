#!/usr/bin/env python3
#
# Builds a new console app which references the library as a project, the way
# users consume it, and checks that it gets the right SDK libraries and loads
# one.
#
#   consumer_app.py portable
#       dotnet build: the output has every platform's library in
#       runtimes/<rid>/native/, and the app runs on this machine.
#   consumer_app.py publish <rid> [--run]
#       dotnet publish -r <rid>: the output has only that platform's library.
#       With --run the published app is run, on a machine of that platform.
#
# A run checks that the app prints the SDK version of native_libraries/sdk.json.
#
# Only the python standard library is used.

import argparse
import json
import os
import subprocess
import sys
import tempfile

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
NATIVE = os.path.join(REPO, "native_libraries")

PROGRAM = """\
using Nabto.Edge.Client;
using Nabto.Edge.ClientIam;

using var client = NabtoClient.Create();
using var connection = client.CreateConnection(new ConnectionOptions());
_ = new IamClient(connection);
Console.WriteLine("SdkVersion " + client.SdkVersion);
"""


def manifest():
    with open(os.path.join(NATIVE, "sdk.json")) as f:
        return json.load(f)


def library_dir(rid):
    """The directory under runtimes/ which has the library of a runtime identifier."""
    return "osx" if rid.startswith("osx-") else rid


def run(*args, cwd=None):
    print("+ " + " ".join(args), flush=True)
    subprocess.run(args, cwd=cwd, check=True)


def create_app(tmp):
    app = os.path.join(tmp, "ConsumerApp")
    run("dotnet", "new", "console", "--framework", "net10.0", "--output", app)
    # Both libraries: IamUtil references NabtoClient, so the runtime identifier
    # also has to reach NabtoClient through it.
    run("dotnet", "add", app, "reference",
        os.path.join(REPO, "src", "NabtoClient", "NabtoClient.csproj"),
        os.path.join(REPO, "src", "IamUtil", "IamUtil.csproj"))
    with open(os.path.join(app, "Program.cs"), "w") as f:
        f.write(PROGRAM)
    return app


def libraries(output):
    """The SDK libraries in an output directory, as paths relative to it."""
    found = []
    for dirpath, _, file_names in os.walk(output):
        for file_name in file_names:
            if file_name in ("libnabto_client.so", "libnabto_client.dylib", "nabto_client.dll"):
                found.append(os.path.relpath(os.path.join(dirpath, file_name), output).replace(os.sep, "/"))
    return sorted(found)


def check_libraries(output, expected):
    found = libraries(output)
    print("SDK libraries in the output: " + ", ".join(found))
    if found != sorted(expected):
        sys.exit(f"consumer_app.py: expected {sorted(expected)}, found {found}")


def check_run(command):
    print("+ " + " ".join(command), flush=True)
    out = subprocess.run(command, check=True, capture_output=True, text=True).stdout
    print(out, end="")
    expected = "SdkVersion " + manifest()["version"]
    if expected not in out:
        sys.exit(f"consumer_app.py: expected '{expected}' in the output")


def expected_libraries(rids):
    return ["runtimes/" + name.replace("/", "/native/", 1)
            for name in manifest()["files"] if name.partition("/")[0] in rids]


def portable(tmp):
    app = create_app(tmp)
    output = os.path.join(tmp, "out")
    run("dotnet", "build", app, "--configuration", "Release", "--output", output)
    all_rids = {name.partition("/")[0] for name in manifest()["files"] if "/" in name}
    check_libraries(output, expected_libraries(all_rids))
    check_run(["dotnet", os.path.join(output, "ConsumerApp.dll")])


def publish(tmp, rid, run_app):
    app = create_app(tmp)
    output = os.path.join(tmp, "out")
    run("dotnet", "publish", app, "--configuration", "Release", "--runtime", rid, "--self-contained", "--output", output)
    check_libraries(output, expected_libraries({library_dir(rid)}))
    if run_app:
        exe = "ConsumerApp.exe" if rid.startswith("win-") else "ConsumerApp"
        check_run([os.path.join(output, exe)])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("portable")
    p = sub.add_parser("publish")
    p.add_argument("rid")
    p.add_argument("--run", action="store_true")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as tmp:
        # On macOS the temporary directory is under /var, a symlink to /private/var. dotnet add
        # reference writes a path relative to the unresolved directory, which MSBuild then resolves
        # from the real one, so work in the real directory.
        tmp = os.path.realpath(tmp)
        if args.command == "portable":
            portable(tmp)
        else:
            publish(tmp, args.rid, args.run)
    print("OK")


if __name__ == "__main__":
    main()
