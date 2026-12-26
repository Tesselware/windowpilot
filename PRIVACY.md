# Privacy note

WindowPilot 0.1.0 works locally on Windows.

## Data read by the MVP

The app reads the visible window titles, process names, available process paths, window bounds, monitor names, monitor bounds and display state from the current desktop. It does not read document contents.

## Data storage

When the user selects "Сохранить снимок", WindowPilot writes a JSON snapshot to:

```text
%LocalAppData%\Tesselware\WindowPilot\last-snapshot.json
```

The selected theme is stored in `settings.json` in the same folder. Files remain under the current Windows user profile.

## Network and telemetry

The MVP makes no network requests and sends no telemetry. There is no account, cloud sync or analytics service.

## Installer removal

Uninstalling the app removes the installed binaries. User snapshots and settings remain in `%LocalAppData%\Tesselware\WindowPilot` so that an update or reinstall does not erase the user's data.

## Future features

Any future restore, export, sync or diagnostic upload feature must add an explicit review of what data leaves the machine and require a separate user action.
