# Security Policy

## Reporting a vulnerability

Please report vulnerabilities privately via GitHub:
**Security → Report a vulnerability** on this repository. Do not open a public issue.

## Design principles

- **No network access.** OpenMagic never opens a connection and has no telemetry or update checker.
- **No key logging.** The keyboard hook only handles key codes in memory and never stores or logs them.
- **No admin rights.** The app runs as a normal user (`asInvoker`) and only writes to
  `%APPDATA%\OpenMagic` and `HKCU`.
- **Battery only.** The keyboard battery reader opens only Magic Keyboard HID collections and requests only battery reports; it never reads key input.
- **Fail-open.** If remapping throws, the original key is passed through unchanged.
- **Own injected keys are tagged** so they are never processed twice, and foreign injected input is ignored.
- **Validated settings.** The settings file is size-limited and every value is range-checked on load.
- **Supply chain.** CI actions are pinned to commit SHAs, NuGet restore uses lock files,
  Dependabot is enabled, CodeQL runs on every push, and releases carry build provenance attestations and SHA-256 sums.

## Verifying a download

```powershell
gh attestation verify OpenMagic-win-arm64.zip --repo Timohone/OpenMagic
```
