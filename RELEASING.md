# Publishing

1. On Windows, close Eyes and install Eyes Mod Suite into a clean test copy of Eyes 2.2.
2. Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\build-release.ps1` (use `-GamePath` if needed).
3. Extract the generated `dist/EyesNightmare-0.2.0-preview-Kibokit-windows.zip` into a separate folder. Test `Install.cmd` and rollback on a disposable game copy. Complete TESTING.md, particularly the win conditions and split-eye view. Verify the SHA-256 file.
4. Create a public `EyesNightmare` repository. Upload the contents of the source archive, not build outputs or game files.
5. Create tag `v0.2.0-preview`, title `Eyes Nightmare 0.2.0 Preview`, use RELEASE-NOTES.md and mark as a pre-release. Attach the Windows ZIP and its `.sha256` file. Do not upload patched game DLLs.
6. If using the Eyes Mod Suite update pack, add `Nightmare.dll|YOUR_GITHUB_OWNER/EyesNightmare|preview|manual` to Config/EyesUpdates.sources. Replace YOUR_GITHUB_OWNER with the actual account. Manual updates are required because Nightmare patches a game assembly.
