# Changes

## v2.2.1 (local build)

- Show a tray icon while the Explorer shortcut helper runs. Open or restore settings from the icon, or exit the helper until next sign-in.

## v2.2.0 (preview)

- Add an optional Ctrl+Alt+G shortcut for the active Explorer tab, independent of the context menu. Enable it in settings to start the helper immediately and at sign-in.

## v2.1.4

- Prefer the system default WSL 2 distribution during setup, diagnostics and launch. Skip known helper distributions during automatic selection.
- Label the system default in settings. Ask for a manual choice if there is no suitable candidate. Previously saved choices are preserved.

## v2.1.3

- Limit elevation to registration, verify the user and recheck the locked MSIX. Package only explicitly listed files.
- Review commands before starting the imported distribution. Confirm missing tools separately and warn about plaintext credentials.
- Offer backup and reset for invalid settings. Read Explorer preferences independently of JSON layout.
- Support testing with a selected WSL 2 distribution. Add automated Windows builds without installation or binary publication.

## v2.1.2

- Focus the first enabled tab when creating multiple tabs.

## v2.1.1

- Bundle local agent logos for the settings window and tab preview.
