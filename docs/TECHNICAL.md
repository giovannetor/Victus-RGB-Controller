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

## 0.1 implementation and evidence

The architecture above includes future work. Version 0.1 uses Core for the interface, mock and one-shot controller, Hp for package lookup and reflection, Cli for parsing, confirmation and logging, and Tests for hardware-free checks. There is no queue, effect engine, WPF or profile storage yet.

Windows PowerShell queries AD2F1837.OMENLightStudio for the current user, filtering publisher ID v10z8vjag6ke6. The LightStudio-ui and nested LightStudioHelper copies on the reference installation were byte-identical. Prefer the primary copy in that case. Reject differing copies or multiple candidates unless an explicit file is supplied. The unsigned managed assembly version is 1.0.0.1. Only SHA-256 BCC6691FA3914FC281272A29346927D4F7F0E0DDC98510694B111496E2F00F74 is accepted, even with an override. Load the checked byte array and resolve mscorlib, System.Management and System.Drawing from the framework. Updates require a fresh review.

Reflection-only IL inspection showed SetZoneColors checks for four entries, obtains an existing buffer, sleeps briefly, replaces four RGB triplets and submits the buffer through the SDK's management helper. Managed IL does not establish where the device stores that data. SetBrightness forwards a byte without proving a safe range. SetFnF4Status calls the brightness setter with fixed values. Neither establishes a validated power contract. No private method was invoked. Keep the endurance gate closed.

The CLI holds a named global mutex during discovery, queries and any write. A contending request fails immediately. Each physical set requires interactive YES. Per-user files under %LOCALAPPDATA%\VictusRGB contain the last attempt's UTC ticks and ARGB value, separate for mock and HP. The controller records attempts before writing, rejects repeats of the last color within 30 seconds and enforces a five-second minimum between attempts. These are conservative software guards. They do not establish safe hardware rates or coordinate unrelated programs. The SDK may block synchronously. No retries.

Local diagnostics discovered and bound the installed SDK. IsLightingSupported printed a management access-denied exception and returned false. The adapter recognizes the reviewed SDK's exception message and reports an error without logging the vendor trace. Silent false results remain ambiguous. The owner subsequently confirmed successful CLI diagnostics and visible red and blue on the reference laptop. Minimum privileges remain unknown. See the [animation safety review](ANIMATION_SAFETY.md).

Local builds used Framework64 v4.0.30319 MSBuild 4.8 with TargetFrameworkRootPath pointing to the extracted build directory of Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3 from NuGet. The machine lacked the targeting pack and dotnet SDK. The README describes the standard developer setup.

## 0.2 effect engine

Core/Animation.cs samples a single finite timeline from elapsed milliseconds. Rainbow traverses six equal hue segments. Breathing scales the RGB channels by a squared sine. Pulse peaks at one quarter of the duration and rests at black for the second half. Fade interpolates RGB channels linearly and clamps at the final color. Channel scaling does not invoke brightness controls.

Preview accepts only the sealed MockLighting backend and an elapsed-time function. It drops duplicate RGB values, skips missed samples, stops on cancellation or rejection, and never queues retries. The CLI returns through PreviewConsole before SDK discovery or static controller setup. It samples a Stopwatch approximately every 50 ms for screen rendering only. The first and last samples use the endpoints. Slow terminals can skip intermediate frames. No preview timing is a hardware recommendation.

Fake-clock tests cover all effects, skipped time, duplicate suppression and stop behavior. A CLI integration test supplies an SDK factory that fails if called. The physical static controller and HP adapter are unchanged.

## 0.2.1 diagnostics
See the [static OMEN review](OMEN_RUNTIME_REVIEW.md) and [Windows observations](DIAGNOSTICS_0.2.1.md). Advanced commands exit before the ordinary HP controller opens. WindowsLighting resolves WinRT through .NET Framework reflection with an eight-second wait per async request. NativeReview reads package files without loading native code. Automated tests use synthetic files, fake sampling and parser checks. The OS and vendor observations are separate local checks.

## Post-0.2.1 priority study
The [driver and priority study](OMEN_PRIORITY_STUDY.md) found foreground availability in a separate GUI probe. The physical response and persistence questions remain open.

## 0.3 WPF
Desktop references Core, Hp and Windows. The CLI shares the Windows diagnostics assembly. The GUI selects either the guarded HP SDK or the restricted LampSession adapter. Previews remain sealed to MockLighting. See [desktop acceptance and evidence](DESKTOP_0.3.md).

## 0.3.1
The owner confirmed the elevated HP SDK GUI path in 0.3. See [controller diagnostics and registration evidence](CONTROLLER_0.3.1.md) for foreground checks, provider visibility and the unsigned MSIX packaging experiment.

## 0.3.2
See [deployment checks](MSIX_0.3.2.md) for the WPF startup fix, verified registration and before/after LampArray measurements.
