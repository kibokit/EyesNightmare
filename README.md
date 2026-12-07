# Eyes Nightmare 0.2.0 (preview)
Author: Kibokit. For Eyes 2.2 Windows, Unity 4.1.2f1, Eyes Mod Suite Loader 0.3.0 / API 0.2.0.

Adds a fourth native difficulty, `nightmare`, with 54/54 sacks and two independently cloned original monster agents occupying both original spawn points. Both agents start active, speed parameter 10. Normal game movement may slow at turns/end of paths. Original eye/key rules remain unchanged (the original unknown-difficulty fallback selects 3 eyes per floor). Nightmare eye view splits the original viewport into two equal side-by-side views, one for each monster. One charge and original duration (3 seconds for keyboard Q) are retained. The second camera copies original camera settings and the replacement shader when available; custom camera-local visual overlays may differ. The split camera is untagged and has no AudioListener. Original viewport is restored on return, death or scene change. During split rendering only, hidden room renderers controlled by CullingArea are temporarily shown and restored after each camera render. Runtime assembly identity stays 0.1.0.0 for already patched games; file version and mod version are 0.2.0. The other three difficulties are untouched by this mod when enabled. The mod can be disabled via Mods, effective after restart, or safe mode; leave the runtime DLL in place until rollback. If the scene fails the 54-sack or clone checks, the mod logs an error and returns to Menu rather than silently running a broken Nightmare.

## Install
Close Eyes. Extract into a fresh folder. In PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -BuildOnly
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

If not on Desktop, pass `-GamePath 'D:\Games\eyes-2.2-windows'`. Installer uses Windows Framework CSC and pinned Mono.Cecil 0.11.5 (downloaded from NuGet, or pass `-CecilPath`). BuildOnly doesn't change game files. Installs only Nightmare.dll, its metadata, EyesNightmareRuntime.dll, and a locally patched copy of the user's Assembly-UnityScript.dll; no original game files are distributed. Base version 0.1.0 was tested by the user; new split-view code has not been compiled on Windows or tested inside Unity.

For the first test, disable Speedrun Tools in the manager and restart. Speedrun 1.0.3 currently assumes three difficulties, 30 seeded sacks and one monster; its seed finder, practice mode and records do not support Nightmare. This installer keeps existing loader and speedrun files and their hooks; it does not upgrade the Speedrun UI or API. If both are enabled, Nightmare reactivates all sacks after the Speedrun generation postfix; do not rely on Speedrun statistics or training features. Existing other-mod validation may mark runs in the original difficulties unranked while Nightmare is enabled. Install Nightmare after Suite and Speedrun; after updating the Suite or Speedrun, re-run the Nightmare installer if needed. Do not mix rollback order.

To restore the immediately previous state, close the game and run `rollback.ps1` with the same GamePath. It refuses to overwrite changed files. Repeated installations create separate backups. Do not delete the runtime DLL manually while patched game assembly refers to it.

## Test
See TESTING.md. Check output_log.txt for `[Nightmare] Nightmare ready: 54 sacks, two monsters ... speed 10`. If the menu returns immediately or an exception appears, send the complete Nightmare log and the install output.

## Public release
Extract the Windows ZIP and run `Install.cmd` (no compiler required for the binary package; .NET Framework 4 and PowerShell 5 are needed). The source package requires the Windows C# compiler. See [RELEASING.md](RELEASING.md) to create the Windows ZIP. The release packaging is not yet tested on Windows. The exit conditions at 53 and 54 sacks have not been independently tested.

## License
Original mod code: MIT (see LICENSE), subject to the author's approval before publishing. See THIRD-PARTY-NOTICES.md.
