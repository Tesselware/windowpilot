# Release notes 0.2.0

## WindowPilot 0.2.0

- Profiles persist in `profiles.json` with named snapshots and timestamps.
- Restore uses a preview step with match counts and warnings.
- Applying a profile creates a backup in `backups/` and supports undo.
- Existing windows can be moved through `SetWindowPos` with monitor work-area clamping.
- Restore never starts new processes and keeps z-order unchanged.
- History records profile saves, restore, and undo operations.
- Global hotkeys save a profile or open restore preview.
- Settings persist theme, confirmation policy and hotkey enablement.
- Profiles can be duplicated, deleted with confirmation, exported and imported as JSON.
- The settings page opens the local data folder for support and backup inspection.
- Release tests include JSON persistence and a read-only Windows restore preview fixture.

## Known limits

- Profiles match windows by process path or process name and prefer an exact title match.
- Windows that are not open are reported as skipped.
- Windows display scaling 125% and 200% still require a dedicated Windows profile QA pass.
- Code signing and an Inno Setup compiler are not part of this environment.
