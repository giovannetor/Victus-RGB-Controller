# OMEN Lighting driver and Windows priority study

**The reference OMEN LampArray became available to a foreground desktop process.** In the controlled run, 24 of 24 active-window samples were available and 0 of 16 hidden-window samples were available. No lighting setter was invoked. Physical response, persistence and endurance remain open.

## Scope

Windows 11 build 26300.10253, Victus 15-fa2xxx, OMEN Light Studio 1.0.72.0. This study follows the [0.2.1 baseline](DIAGNOSTICS_0.2.1.md) and [static SDK review](OMEN_RUNTIME_REVIEW.md). No application release or changes to the production CLI. The probe was a temporary, unpackaged x64 .NET Framework WinForms process using the 0.2.1 WinRT query logic. It did not register a provider, request elevation to change settings, stop services or issue color commands. Opening and releasing an array can change arbitration and thus what other apps display.

## Driver versus background controller

| Component | Evidence and role |
| --- | --- |
| OMENLighting | Service Control Manager reported a running, demand-start kernel driver (type 1, start 3), backed by OMENLighting.sys. It has no ordinary desktop process to move in the app priority list. |
| Device package | Installed HP INF declares HIDClass, KMDF 1.15, vhf as a lower filter and DriverVer 03/26/2025,17.31.12.32. The file version resource separately reports 10.0.10011.16384. |
| Virtual endpoint | The 0.2.1 lookup again observed VHF and OMENLighting ancestry. WinRT reported 0461:0001, Scene, four logical Control lamps, connected and enabled. |
| OMEN Light Studio | Installed package declares the com.microsoft.windows.lighting app extension. LightStudio-background was running in the successful test. A running process does not identify the active controller. |
| Victus CLI | Unpackaged diagnostic executable with no ambient controller registration. A foreground terminal window alone does not establish that its CLI child is the foreground application. |

Driver SHA-256 was `0570D3E314A693B42EBC2681C133BB216054C0F34ACB22DF939670D5A6AB7940`. The PE import table includes IoWMIOpenBlock, IoWMIQueryAllData and IoWMIExecuteMethod. This establishes dependencies only. It does not show which path handles a frame or whether a hardware update is persistent. No driver entry points, raw management commands or private interfaces were exercised.

[Microsoft's VHF description](https://learn.microsoft.com/en-us/windows-hardware/drivers/hid/virtual-hid-framework--vhf-) explains the virtual HID stack. The observed device path supports a Windows-facing virtual endpoint. It does not establish the downstream route from the driver to physical LEDs. No conclusion about a safe hardware rate follows from the reported 1 ms interval.

## Priority settings verified in Windows

Both the global Dynamic Lighting page and the OMEN Lighting device page showed Dynamic Lighting enabled and foreground precedence enabled. On both pages the Windows Dynamic Lighting background controller ranked first and OMEN Light Studio second. The selected effect was Breathing. Its presence in Settings says nothing about a visible response. No switches, rankings or effects were changed.

The global provider entries agreed with the UI. The OMEN package manifest confirms registration eligibility. The reviewed Aurora WindowsLightingDeviceInfo.UpdateIsWindowsLightingProviderOls implementation also contains a device-specific provider check for a special device class. Its internal boolean is not a Windows ownership query.

[Windows settings guidance](https://support.microsoft.com/en-us/windows/hardware/input-devices/control-dynamic-lighting-devices-in-windows) distinguishes foreground precedence from background priority. [Microsoft's developer documentation](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray) describes the package identity and app extension required for ambient control. A foreground-only diagnostic can operate without that registration.

## Focus experiment

The earlier automated CLI returned unavailable for all 13 samples. Exploratory window tests showed that visibility alone was insufficient. A visible but inactive window returned false. An initial worker-thread test opened the array before showing the window and saw no true samples. Its activation flag did not reliably track hiding, so it is excluded from the controlled counts. A launch that timed out waiting for activation collected no samples.

For reproduction outside CI, use a temporary GUI executable with its own message loop. Wait until the form is visible and Form.ActiveForm matches it before opening the sole array on the UI thread. Use the 0.2.1 selector and FromIdAsync, preserve the same object throughout and read IsAvailable at approximately 250 ms intervals. Record visibility and active form for every sample. Pump window messages between observations. Hide the form after sample 23 and continue through sample 39. Release the object and exit. Never set colors, brightness or IsEnabled. Abort if device selection is ambiguous. The shipped CLI does not implement this window experiment.

| Samples, zero-based | Window state | Available | Interpretation |
| --- | --- | --- | --- |
| 0–23 | Visible and active | 24/24 | Access reported through the last active sample at 5.910 s |
| 24–39 | Hidden and inactive | 0/16 | First hidden sample at 6.219 s was already unavailable, through 10.114 s |

[IsAvailable](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.isavailable) reports control for the calling process. This single paired observation supports a foreground route with OMEN running. It does not isolate opening time, UI thread, visibility, launch context and focus independently. It cannot establish an exact revocation delay, prove the earlier CLI failure had a single cause, identify the next controller or guarantee reacquisition. No physical LED mapping or color response was tested.

## Implications before 0.3

- Preserve the existing priority order and services. No evidence here requires disabling OMEN, modifying the driver or raising application privileges.
- A future foreground UI can test availability after activation, subscribe to AvailabilityChanged and device removal, and stop output on loss of access. Keep the local preview independent. Never fall back to repeated SetZoneColors calls.
- Before any physical trial, separately authorize a bounded test with an observed baseline and recovery plan. Do not equate reported access with physical acceptance. Keep the [animation safety criteria](ANIMATION_SAFETY.md) in force.
- Background support would be a separate packaging and user-priority decision. This study neither implements 0.3 nor registers an ambient controller.

## 0.3 follow-up
A later repeat returned unavailable for all 24 active and 16 hidden samples. The positive observation above was session-specific. See the [desktop report](DESKTOP_0.3.md).
