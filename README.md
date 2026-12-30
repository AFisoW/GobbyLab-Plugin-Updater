# GobbyLab Plugin Updater

[![Download GobbyLab Plugin Updater](https://img.shields.io/badge/Download-Plugin%20Updater%201.5.0-7543ad?style=for-the-badge)](https://github.com/AFisoW/GobbyLab-Plugin-Updater/releases/download/v1.5.0/GobbyLab.Plugin.Updater-1.5.0.zip)

[Windows releases](https://github.com/AFisoW/GobbyLab-Plugin-Updater/releases) · Easy Red 2 · GPL-3.0-only

**Only the GobbyLab Plugin Updater updates itself automatically.** Starting with 1.2.0, it checks for a newer stable build at startup, verifies the signed ZIP and restarts before showing the window. **Plugin updates always require a click.** Choose **Update** for one installed plugin or **Update All** for all available upgrades.

**Using Updater 1.1.0 or earlier?** [Upgrade the updater manually once](https://github.com/AFisoW/GobbyLab-Plugin-Updater/releases/latest) before updating Redux Control Center. Older builds expect the former ZIP name.

[Changelog](CHANGELOG.md) · [Redux plugin downloads](https://github.com/AFisoW/Easy-Red-2-Redux#downloads)

Compare **Installed**, **Latest** and **Previous** for six supported components. The count shows how many installed plugins have an available upgrade.

| Component | Release selection | Installed DLL |
| --- | --- | --- |
| [Battle Hardened](https://github.com/sudravirodhin/easy-red-2-ai/releases) | Latest stable vX.Y.Z, Plugin-Only ZIP | EasyRed2HumanAI.dll |
| [Redux Minimap](https://github.com/AFisoW/Easy-Red-2-Redux/blob/main/releases/minimap.json) | Minimap manifest and matching minimap-vX.Y.Z tag | ER2.ReduxMinimap.dll |
| [Redux Control Center](https://github.com/AFisoW/Easy-Red-2-Redux/blob/main/releases/configurator.json) | Control Center manifest and matching configurator-vX.Y.Z tag | Redux.ModConfigurator.dll |
| Personal Modpack QoL | qol.json and matching qol-vX.Y.Z tag | ER2_PersonalModpack_QoL.dll |
| [Redux Combat Feed](https://github.com/AFisoW/Easy-Red-2-Redux/blob/main/releases/combatfeed.json) | combatfeed.json and matching combatfeed-vX.Y.Z tag | ER2.ReduxCombatFeed.dll |
| Historical IR | ir.json and matching ir-vX.Y.Z tag, bundleSet 55I | ER2_HistoricalIR_55C_Unified.dll |

## Release notes

Choose **Changelog** beside a plugin to open the GitHub release for **Latest** in your default browser. After a successful refresh the link follows the new version, even if you have an older version installed. The button above the list opens the release notes for the running updater.

Installed plugins are checked first. Missing plugins can display release notes but cannot be installed here. When no verified release is available, the button stays disabled. Historical IR uses the same rule until a matching public manifest and release are available. No browser opens automatically.

## Updating and restoring plugins

Close Easy Red 2. Choose **Update** for one plugin or **Update All** for the listed available upgrades. Each installation runs separately with the usual checks, backup and rollback. Review the final results and check the log for failures. Plugin updates are always manual.

**Restore Backup** offers only the immediately preceding verified DLL for this installation path. Check both versions before confirming. The current DLL is replaced without creating a second backup. Use **Update** to return to the latest version. Settings stay in place.

A dash in **Previous** means no eligible version could be verified. New updates record hashes of both local files beside previous.bak. Older backups require a matching record in Updater.log or its rotated copy. Missing records, changed files and mismatched versions disable restore. These local integrity checks assume a trusted local user account.

## Version 1.3.0

Adds manual updates for installed copies of Redux Combat Feed. The updater continues to check its own signed releases on startup.

## Version 1.2.0

Extract the program to a writable local folder outside the game. Keep the name `GobbyLab.Plugin.Updater.exe`. Run normally as your Windows user. Hold Shift to skip the self-check and saved game path, or use `--skip-self` to skip just the self-check. Elevated sessions and renamed executables skip self-update. If GitHub is unavailable or the five-second check expires, the existing application opens.

The updater checks the release URL, ZIP and signature digests, pinned RSA signature, EXE identity and version before starting the new build. The verified build waits for the old process to exit and replaces the EXE with a backup. If the new process exits before confirming startup, the updater attempts a rollback. A slow startup keeps the .bak beside the program for manual recovery. Close all updater instances before recovery. See the local Updater.log for details.

## Version 1.1.0

Historical IR support is staged. Until an IR release manifest is available, “No manifest” is expected for that row. Other plugins can still be updated. This version recognizes the original QoL 0.1.20 and IR 0.5.0 builds by exact SHA-256. Keep both original 55I bundles next to the IR DLL. The updater verifies them and leaves them in place.

## Version 1.0.0

First multi-plugin release based on the [standalone Battle Hardened Updater](https://github.com/AFisoW/Battle-Hardened-Updater). Both tools share a single-instance lock to prevent concurrent changes. Each tool has its own settings, log and backups. This tool stores them under `%LOCALAPPDATA%\GobbyLab\Plugin Updater`. The most recent backup for each DLL is under `Backups\<target ID>\previous.bak`.

On startup the updater checks detected plugins in sequence. A missing plugin shows **Not installed**. A failed check is confined to its row. Once scanning finishes, other available updates remain selectable. Use **Check for updates** to retry. **Current** means the versions match, not that every local byte was checked against a release. **Newer locally** prevents a downgrade.

Each Redux manifest must identify its component, repository, plugin ID, DLL, tag, archive and both SHA-256 values. The updater checks the archive digest against GitHub release metadata and the extracted DLL against the manifest. Each source is pinned in `BH/Component.cs`. New plugins using the same packaging conventions can be registered there. Add matching test fixtures and verify the layout when expanding the list.

## Trust and verification

**No Windows Authenticode signature.** Automatic updates require a detached RSA-3072 signature on the exact application ZIP. The first manual download still requires a trusted starting copy. SHA-256 detects changes relative to the expected hash. It cannot prove who built the executable. Anyone able to replace both the file and its published checksum can make a modified file pass. This applies to plugin downloads and GitHub metadata too. A second checksum hosted by the same account is not an independent trust anchor. Compare with a hash obtained separately from a trusted source, inspect the tagged source or build it yourself.

Download the application ZIP and SHA256SUMS.txt from the same release. Compare the entire ZIP hash before extracting and the EXE hash afterwards. In PowerShell, run `Get-FileHash -Algorithm SHA256 -LiteralPath 'path-to-file'` for each file. For self-update, each stable release must include GobbyLab.Plugin.Updater-X.Y.Z.zip and its raw .zip.sig file. Sign the final ZIP using tools/Sign-Release.ps1 on the maintainer’s Windows account. Changing the signing key requires a migration or a manual install.

## How updates work

1. Close Easy Red 2. Run the updater outside the game directory on Windows 10/11 x64 with .NET Framework 4.8 and internet access. Check the detected folder, or use **Browse**. The saved folder takes priority over Steam detection. Hold Shift on startup to skip the saved path.
2. Check versions and choose **Update** or **Update All** for available upgrades. Keep the game and other installers closed until completion. Downgrades require a separate Restore Backup confirmation. No background service or GitHub token is needed.
3. The updater checks the existing game, BepInEx core and plugin folder, DLL identity and version. Missing or duplicate targets block the corresponding row. Linked folders in the plugin tree can block all rows. Only the matching installed DLL is replaced. No configuration edits or first installs.
4. Release metadata must identify one stable release and one matching uploaded ZIP. HTTPS requests have timeouts and bounded size. API redirects are rejected. Asset redirects must stay on github.com, release-assets.githubusercontent.com or objects.githubusercontent.com with the default HTTPS port and no credentials. Size and full GitHub SHA-256 are checked before reading the ZIP.
5. The updater rejects unexpected DLLs, duplicate entries and unsafe paths. It checks the selected entry's headers, length and CRC, backs up the old DLL, stages the new one beside it, verifies identity and version, rechecks the target and game process, then replaces and verifies the installed file. A failed replacement triggers a recovery check and rollback when needed.

## Support and recovery

**Open log** shows the local log. Remove usernames and paths before sharing it. A later update replaces the single verified backup for that DLL. If recovery fails or power is lost, keep the game closed, check the exact paths in the log and restore the matching previous.bak to the original DLL location. GitHub rate limits can temporarily prevent checks.

## Development

Use .NET SDK 8.0.408 or compatible with .NET Framework 4.8 reference assemblies (restored via NuGet when needed). From the repository root run

```powershell
dotnet build -c Release
dotnet run --project tests -- (Get-ChildItem bin/Release/net48/*.exe).FullName
```

Tests load the specified EXE under .NET 8 and use temporary folders. They download pinned release fixtures and check them against the recorded GitHub digests. They never run the downloaded plugins. They simulate a running game and a failure after replacement. They do not exercise native Windows UI, Steam registry lookup or actual game interaction. The two Redux upgrade tests use synthetic 0.6.9 assembly metadata and the published Redux Minimap 0.6.10 and Redux Control Center 0.6.11 ZIPs. The Battle Hardened upgrade uses 1.3.15 and 1.3.16 release archives. For live checks of all registered downloads once published without installation run

```powershell
dotnet run --project tests -- (Get-ChildItem bin/Release/net48/*.exe).FullName --live
```

Before release, also exercise browsing, Shift discovery, second launch, a running game, updating and reopening on Windows.

## License and origin

Copyright 2026 GobbyLab contributors. GPL-3.0-only, see [LICENSE](LICENSE). The GobbyLab updater code and icon were confirmed as original project work by the maintainer. The baseline C# was reconstructed with ILSpy from GobbyLab's own Battle Hardened Updater 1.0.0. No Battle Hardened source, game assets, plugin binaries, decompiler or third-party updater code are bundled. Plugin names identify compatibility only. This independent project is not an official game or Battle Hardened release.

**Make your OWN experience. We just make it easier.**

---

*All I wanted was a minimap. With a black circle.*
