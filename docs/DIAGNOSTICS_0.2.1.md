# 0.2.1 diagnostic results

## Reference run

Tested locally on the Windows 11 Victus 15-fa2xxx with Light Studio 1.0.72.0. The CLI ran under automation. A measurement in an interactive foreground terminal may differ. The [earlier static review](OMEN_RUNTIME_REVIEW.md) describes the installed package before these runtime observations.

| Observation | Result |
| --- | --- |
| Enabled LampArray interfaces | 1 |
| Windows device ancestry | HID via Virtual HID Framework (VHF), HP OMENLighting service |
| Hardware vendor and product reported by WinRT | 0461:0001 |
| Array kind and state | Scene, connected and enabled, no virtual key mapping |
| Logical lamps | 4, each reporting Control and RGB level counts 255/255/255 |
| Minimum update interval and per-lamp update latency | Both reported 1 ms |
| Availability to the diagnostic process | False in 13 samples spaced about 250 ms apart, zero observed transitions in the final run |
| Process snapshot | LightStudio-background present. LightStudio-ui, LightStudioHelper and OMENCommandCenter absent under those names |
| Ambient lighting hints | Global flag 1. A separate local read found one device entry with flag 1. The CLI reports only the global flag |

No colors, brightness, enable flags or registry settings were written. No services were changed. Opening the array may temporarily affect priority. The enabled state describes the array. [IsAvailable](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.isavailable) describes control by this process. Foreground state, settings and [Windows priority rules](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray) can affect availability. The sample does not identify an owner or prove an OMEN conflict. Polling can miss brief transitions.

The CLI requests the [device instance and parent properties](https://learn.microsoft.com/windows/apps/develop/devices-sensors/device-information-properties) for up to three nodes on a single interface. Only recognized ancestry flags and model codes are emitted. InterfaceVID:PID can be unknown when an interface path lacks the model codes. The probe reads HardwareVID:PID independently. A missing ancestry flag means the signal was not observed within this lookup.

The array reports [Scene](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparraykind), not Keyboard. No mapping between logical indices and physical LEDs has been proven. [MinUpdateInterval](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.minupdateinterval) is an interface constraint. Neither reported time measures physical response, guarantees 1000 updates per second or establishes a safe write rate.

## Cross-check against the installed package

In Aurora.dll, DeviceChangeHelper initializes HpNbVid to 0461. In the VHF branch of WindowsLightingDeviceInfo's constructor, PID 0000 or 0001 maps to FourZoneKb (65539), while 0003 maps to FourZoneAniKb (65553). There are later system-specific overrides. The CLI reports a version-specific hint only for 0461:0001 and 0461:0003 with both VHF and OMENLighting ancestry. This supports the ordinary path identified independently for OneZoneWithNumpad. No runtime tracing of a write was performed.

A second PE export-table review of OmenLightingSDK.dll 1.0.0.17 confirmed the following distinct, non-forwarded entries. The ordinal values apply only to this binary.

| Export | Ordinal |
| --- | --- |
| OmenLighting_Keyboard_SetMultiColorAnimation | 54 |
| OmenLighting_Keyboard_SetPresetColorAnimation | 55 |
| OmenLighting_Keyboard_SetSingleColorAnimation | 56 |
| OmenLighting_Keyboard_SetStatic | 57 |

The CLI compares the five top-level package files with the SHA-256 fingerprints in the [static review](OMEN_RUNTIME_REVIEW.md). It reports previously reviewed exports when the native DLL matches. It never loads the native DLL, calls these functions or infers support on a changed binary. Missing or changed files fail the overall check. No supported calling contract for this SKU was found. Distinct entries do not establish device support, streaming, volatility or endurance.

## Decision and follow-up

Keep all animations simulated. If needed, compare a foreground terminal probe with this snapshot using the same settings. If availability changes, record the context without assuming the cause. The [safety criteria](ANIMATION_SAFETY.md) still apply to every physical interface. Neither availability nor the existence of native symbols removes the need for HP guidance on supported use and persistence.

## Follow-up
A [separate foreground-window study](OMEN_PRIORITY_STUDY.md) subsequently observed availability for the active GUI process. The CLI results above remain specific to their original process context.
