# GobbyLab Plugin Updater 1.5.0

- Open the exact GitHub release shown under Latest with the Changelog button on each plugin row.
- Read release notes even for missing plugins when release metadata is available. Missing plugins remain excluded from Update and Update All.
- Open the running updater’s release notes from the header. Browser links open only on request.

# GobbyLab Plugin Updater changelog

## 1.4.0

- Show Installed, Latest and Previous versions plus an available-update count.
- Restore Backup confirms the component and both versions. It uses the one existing backup slot without rotating it. No configuration files are restored.
- Update All processes available upgrades for installed plugins in order. A failure is reported per component and independent updates continue.
- Individual update buttons, verification, automatic rollback after failed installation and signed self-update remain available. Plugin updates always require a user action.

## 1.3.0

- Added Redux Combat Feed as a sixth independent plugin. Checks the installed ER2.ReduxCombatFeed.dll against the combatfeed manifest, release and checksums.
- Signed startup updates still cover the updater only. Choose Update on an individual plugin to install it. First installations remain manual.

## 1.2.0

- Added automatic updates for the **updater application only**. On normal startup, a newer stable version is verified and launched before the window appears. **Plugin updates always require a separate click for each plugin.**
- Requires a detached RSA signature for application updates. If GitHub is unavailable or verification fails, the current version opens. The updater keeps a backup during the restart and attempts to restore it if the new process exits before opening its window.
- Displays **Redux Control Center** and recognizes both the new ZIP name and the earlier Configurator releases. The standalone Battle Hardened Updater is unchanged.

**Using Updater 1.1.0 or earlier?** [Upgrade the updater manually once](https://github.com/AFisoW/GobbyLab-Plugin-Updater/releases/latest) before updating Redux Control Center. Older builds expect the former ZIP name.

## 1.1.0

- Added Personal Modpack QoL and Historical IR detection. A missing manifest disables only that row.

## 1.0.0

- Introduced independent updates and backups for Battle Hardened, Redux Minimap and Redux Configurator.
