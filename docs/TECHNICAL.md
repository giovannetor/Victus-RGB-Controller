# Technical evidence

## Verified on physical hardware (user test, 2026-12-21)
- HP Victus 15-fa2xxx, SKU BM1M3EA#ABZ; Windows 11.
- OMEN Light Studio 1.0.72.0; Gaming Hub 1101.2612.3.0.
- Local assembly `OmenFourZoneLighting.dll` under the Light Studio package.
- Type `Omen.OmenFourZoneLighting.FourZoneLighting`.
- Public static methods: `bool IsLightingSupported()`, `KeyboardType GetKeyboardType()`, `bool IsTurnOn()`, `bool GetLightBarSupport()`, `bool SetZoneColors(System.Drawing.Color[])`, `bool SetBrightness(byte)`, `bool SetFnF4Status(bool)`.
- Query results: True, OneZoneWithNumpad, True, True respectively. LightBar result does not establish a physical light bar.
- Four identical Color values passed to SetZoneColors successfully changed the physical keyboard to red and blue. Four logical slots do not establish four physical zones.
- Seven sequential changes, one second sleep after each call: red 122 ms, orange 106, yellow 107, lime 88, cyan 110, blue 127, magenta 112. All returned True and user confirmed physical response. Mean 110.29 ms; theoretical serial throughput 9.07 calls/s, NOT sustained safe rate.
- Windows LampArray exposed four logical lamps but IsAvailable was False; Windows effects did not change keyboard. OpenRGB did not provide verified physical control.

## Unknowns / release gates
Persistence and write endurance, sustained safe rate, privileges required, brightness range and semantics, SDK version compatibility, competing software, sleep/resume, physical light bar. Do not infer safety from a successful return. Do not call private Execute, raw WMI commands, EC or firmware writes. Inspect managed IL and downstream protocol read-only; if persistence cannot be established, leave continuous effects disabled. Reboot persistence observations alone cannot distinguish firmware storage from software restoration.

## Architecture
Core: RGB value, effect math, backend interface, serialized scheduler, fake backend. HP adapter: locate installed package, validate expected assembly/type/signatures, query capability, explicit one-shot write with four equal colors. CLI: diagnostics and explicit static set. WPF: view models and UI, no hardware calls on UI thread. One writer across processes, cancellation, bounded queue (latest desired color), deduplication, stop on error, no automatic retries, no hardware writes in CI. Never silently elevate or change services. Log timings and errors without personal identifiers.
