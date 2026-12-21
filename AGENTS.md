# Instructions for Codex / OpenCode
Read README, ROADMAP and docs/TECHNICAL.md before changes. Work on one requested version only. Start by inspecting git status and existing code; preserve unrelated changes. Implement small testable changes, run build and tests, update documentation and changelog, report actual results and blockers. Never claim hardware tests performed in CI or on Linux. Use English code and docs.

For v0.1 create a .NET Framework 4.8 x64 solution with Core, HP adapter, CLI and tests. Use reflection against locally installed SDK, not a bundled DLL. Support explicit path override, reject missing/ambiguous SDKs, validate signatures and capability. Diagnostics must not write colors. Static set must be explicit, validate RGB, serialize writes, report false/exception as failure. Do not implement brightness writes until semantics verified. Test fake backend, invalid input, missing SDK and error handling. Add Windows CI with no hardware access. Document exact build and usage commands.

Safety: no raw WMI/EC/firmware commands, no driver modifications, no continuous hardware writes until persistence and safe rate are established. Effect previews may use fake backend only until then. No proprietary binaries, private logs, machine names or serial numbers in git. No automatic service changes. Do not invent compatibility or benchmarks. Ask owner for physical acceptance when needed.

## 0.1 maintenance
The owner accepted 0.1 including red and blue. Keep 0.2 previews mock-only under docs/ANIMATION_SAFETY.md. Run both x64 configurations and the standalone mock suite per README. Review any new HP binary offline before changing the digest. Preserve the interactive confirmation and never put physical commands in CI.

## 0.2.1 maintenance
Keep advanced diagnostics separate from physical writes. Never probe a real LampArray in CI. Preserve explicit --probe, reject ambiguous targets and avoid logging instance IDs. Refresh review fingerprints only after offline inspection.

## 0.3 maintenance
Run the desktop executable with --smoke for offline UI verification. Keep CI hardware-free. Never drive Send once automatically. Keep the foreground and target checks, typed confirmation, shared controller safeguards and independent mock preview.

## 0.3.1 maintenance
Keep elevation explicit and HP-specific. Do not replay actions after restart. Keep signing and deployment separate from the offline lab build. Never register ambient providers, alter priorities or change trust automatically.
