# Roadmap

Each version requires tests, documented limitations and a changelog entry. Hardware acceptance must be reported by the owner, never fabricated.

| Version | Scope | Acceptance |
|---|---|---|
| 0.1 | SDK discovery, diagnostics, static CLI, fake backend | Windows build, mock tests, explicit red/blue physical test, clear unsupported-device errors |
| 0.2 | Effect engine: rainbow, breathing, pulse, fade | deterministic fake-clock tests; live mode gated on documented persistence/endurance evidence and bounded owner-approved testing |
| 0.2.1 | Windows Dynamic Lighting and native SDK diagnostics | Completed on reference Windows 11 installation, 73 mock tests per configuration. Live output still gated. |
| 0.3 | WPF, HP static control, manual LampArray test | Owner confirmed HP GUI static control as administrator. LampArray unavailable. |
| 0.3.1 | HP restart, controller diagnostics and MSIX feasibility | Offline tests passed. Unsigned package built. Installation and physical Windows output unverified. |
| 0.3.2 | MSIX lighting provider trial | Installed and registered. LampArray unavailable at default rank 3. |
| 0.4 | Profiles and effect editor | versioned JSON, validation, atomic saves, import/export |
| 0.5 | Tray and startup | opt-in startup, single instance, suspend/resume handling, no automatic live effects by default |
| 0.6 | Audio sync | local audio analysis, explicit opt-in, no recordings, same safety gate |
| 0.7 | Screen sync | local sampling, opt-in, no screenshot retention |
| 0.8 | Sensor sync | temperature/battery sources, missing-data fallback |
| 0.9 | Compatibility | evidence-based model/SDK matrix, no blind hardware probing |
| 1.0 | Release | installer, uninstall, docs, licenses, reproducible Windows build, hardware acceptance |

## Current checkpoint
0.1 implemented. Local Windows Debug and Release builds and 31 hardware-free tests passed in both configurations. Read-only HP diagnostics encountered access denied. The owner subsequently confirmed diagnostics and physical red/blue acceptance. 0.2 implemented all four mock previews with deterministic clock coverage. Both local x64 configurations passed 53 tests. Live mode remains blocked by [persistence and endurance questions](docs/ANIMATION_SAFETY.md).

0.3 has a [desktop acceptance checklist](docs/DESKTOP_0.3.md). Profiles and persistent settings remain outside this version.
