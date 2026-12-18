### Changed
 * The SDK libraries are copied to `runtimes/<rid>/native/` in the app's output,
   and the library loads the one for the platform the app runs on. A portable
   build works on every supported platform; before, it only had the library of
   the platform it was built on. `dotnet publish -r <rid>` copies only that
   platform's library.
 * The libraries are pinned to a nabto-client-sdk-releases tag by
   `native_libraries/sdk.json`, with the SHA-256 of each file, and updated with
   `build-scripts/update_sdk.py`. The SDK's `third-party-licenses.md` is
   committed with them.
 * When the SDK library can't be found, the `DllNotFoundException` names the
   platform and the path which was tried.

