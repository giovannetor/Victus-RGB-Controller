# OMEN Light Studio runtime lighting review

**Decision for the Victus 15-fa2xxx, BM1M3EA#ABZ, OneZoneWithNumpad:** keep physical control limited to confirmed one-shot requests. The installed software has multiple lighting paths. No reviewed evidence establishes a supported, volatile and rate-bounded animation path for this keyboard. A future UI can use the existing mock engine independently.

This static review predates the [0.2.1 Windows observations](DIAGNOSTICS_0.2.1.md).

## Scope and reproducibility

Static inspection of the installed AD2F1837.OMENLightStudio 1.0.72.0 package used Mono.Cecil 0.11.6 to read managed metadata and IL, plus a separate PE export-table inspection for the native SDK. No target code was invoked. No device handle was opened, shared state modified or color issued. The baseline keyboard type and LampArray observation come from the earlier [hardware record](TECHNICAL.md). This review did not read the live cached keyboard type, capture a running session, inspect firmware or establish a minimum privilege level.

| File in LightStudio-ui | SHA-256 |
| --- | --- |
| Aurora.dll | 76E9351A5F2B613CE9F5F62BEE653E5C95B16F0E5E0D7F58D60DC78B5804683A |
| CommonLib.dll | A1743922E43C47A243713293C5B1C29312806D32DCD0481A9E9D513839E8C2AE |
| LightStudioHelper.exe | BA71F646AC8D321B5960A2394A70575B048FE9DB55610CC236EED5D395507D30 |
| OmenFourZoneLighting.dll | BCC6691FA3914FC281272A29346927D4F7F0E0DDC98510694B111496E2F00F74 |
| OmenLightingSDK.dll | 0448C67304B43A0AB5A282B3C54AD131F436F1F7B5A57575CB75BFF976C29C93 |

The helper and CommonLib copies under LightStudioHelper matched their top-level counterparts. Recheck the selection logic after package updates. These fingerprints identify the evidence, not a new binary allowlist.

## How Light Studio selects the keyboard path

1. CommonLib SystemInfoHelper.GetKeyboardType reads a cached KbType as a nullable Omen.OmenFourZoneLighting.KeyboardType. The reviewed enum assigns 4 to OneZoneWithNumpad and 5 to OneZoneWithoutNumpad.
2. CommonLibHelper.IsSupportFourZoneAnimationLighting requires keyboard type 1 or 2 **and** Is26AfterCycle. The latter compares a parsed platform cycle number with 260 using strict greater-than. Type 4 fails the first condition regardless of the cycle. No interpretation of the cycle as a calendar date is required.
3. In Aurora DeviceChangeHelper.CheckPlatformDevice, the relevant platform branch at IL_01BA selects FourZoneAniKb (65553) when that predicate succeeds. Otherwise types 1, 2, 4 and 5 select FourZoneKb (65539) at IL_01F4. Platform discovery and user settings can suppress output entirely. Aurora.Devices.Omen.OmenFourZoneLighting also uses the predicate in its constructor.
4. OmenDevices.Initialize obtains the four-slot adapter. OmenDevices.UpdateDevice dispatches through IOmenDevice.SetLights. When active, OmenFourZoneLighting.SetLights composes four logical colors. SetColorData sends FourZoneLightingData through a memory-mapped storage abstraction. Only FourZoneAniKb sets Type to 1. Shared memory here is host-side transport. It says nothing about device-side storage.
5. LightStudioHelper.Program.ThreadLightingUpdate reads that data, checks for a color change and branches on Type. Type 1 calls SetLightBarColors. The ordinary branch checks IsTurnOn and calls **SetZoneColors**, the same SDK method used by 0.1. The loop includes a 33 ms sleep and additional conditional delays. Polling, changed-frame delivery and physical storage operations are different quantities. This is neither a 30 Hz guarantee nor permission to send repeated writes.

The name FourZoneKb does not prove four physical zones. GetLightBarSupport returning true does not qualify this keyboard for FourZoneAniKb. Do not impersonate a different type, inject shared-memory frames, or call the light-bar path as a substitute.

## Native keyboard animation functions

OmenLightingSDK.dll 1.0.0.17 exports OmenLighting_Keyboard_SetSingleColorAnimation, OmenLighting_Keyboard_SetMultiColorAnimation and OmenLighting_Keyboard_SetPresetColorAnimation. The inspected Aurora OmenKeyboard adapter imports a static setter and uses it in SetLights. Its platform selection switch does not include 65539 or 65553. The separate four-slot adapter described above has no demonstrated binding to those native animation exports.

An export name cannot establish a supported handle, signature, device list, preset execution location, persistence policy or arbitrary frame streaming. No public contract for these exports on the target SKU was identified. Dynamic dispatch elsewhere cannot be ruled out. [HP's Light Studio guide](https://support.hp.com/gb-en/document/ish_9282184-5659745-16) describes user-facing effects without providing those guarantees.

## Windows Dynamic Lighting

A separate Aurora WindowsLightingDevices.UpdateDevice path uses WindowsLightingDeviceInfo.SetLighting and LampArray.SetColorForIndex. The creation state machine calls LampArray.FromIdAsync. This is a real public API candidate. The existing physical record exposed four logical lamps but IsAvailable was false and Windows effects had no visible result. No new availability measurement was taken.

Microsoft documents [process availability](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.isavailable), [foreground and background priority](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray) and [minimum update interval](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.minupdateinterval). Availability can change. The interval applies to that LampArray interface only and supplies no wear guarantee for SetZoneColors.

## Recommended next checks

- If pursuing live output, first identify the actual keyboard LampArray and inspect its lamp count, availability, availability transitions and minimum interval in a separately authorized foreground diagnostic. Avoid logging unique device IDs. Do not request exclusive control or change user settings automatically. Opening a LampArray may itself affect arbitration.
- Ask HP whether this exact SKU supports a documented runtime endpoint, whether repeated updates persist, what triggers a save, and which sustained rate and duty cycle are supported. Request confirmation for the specific interface under consideration.
- Keep the [0.2 safety criteria](ANIMATION_SAFETY.md). Even if Windows reports availability, require separate evidence and owner authorization before a bounded physical trial. No automatic fallback to repeated static writes. Preserve mock-only previews if proceeding to a graphical interface.
