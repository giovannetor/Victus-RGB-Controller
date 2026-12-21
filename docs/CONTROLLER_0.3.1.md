# 0.3.1 Windows controller investigation

## Acceptance and evidence

The owner confirmed a physical static color change from the **0.3 HP SDK GUI** after starting as administrator on the reference Victus. The normal launch had failed the HP support query. The same owner reported LampArray unavailable on both normal and elevated launches. Elevation is an observed workaround for this HP installation. It is not a general requirement for every compatible device.

0.3.1 keeps both physical paths manual. Local x64 Debug and Release builds each passed 86 automated tests and the WPF offline smoke test. The tests cover redaction, event registration and removal, sampling counters, target restrictions and existing safeguards. The interactive check used the standard desktop token. It verified the HP error and restart button, the Windows connection, diagnostics, refocus and disconnect. No UAC prompt was initiated and no color was sent. The new restart flow and physical operation in 0.3.1 still require owner acceptance.

## Using the diagnostics

1. Close any other Victus window you no longer need. Start the portable desktop executable normally. For an HP SDK query error on this machine, **Restart as administrator for HP** asks Windows for elevation. The original window closes after process launch succeeds. Cancelling leaves it open. The new process receives no arguments, confirmation, selected color or pending request. It starts with the normal read-only check. Re-select a color before any intended HP change.
2. For Windows testing, use **LampArray · Test** and **Connect** in a normal foreground window. Expand **Windows lighting diagnostics**. Opening the endpoint can affect arbitration. Refresh updates the package, controller and process snapshot without sending colors. The global snapshot also works before connecting. The device-specific entry requires a matching interface ID.
3. Check Foreground, Ready samples, Transitions and WinRT events. A ready sample requires the selected OMEN device to be connected, enabled and available. Sampling runs roughly every 400 ms while focused. A notification cancels pending confirmation and requests a fresh check. Events and sampled transitions can differ. The app falls back to polling if the event accessor is unavailable. Disconnect clears session counts and removes the event handler.
4. If unavailable, check Windows Settings > Personalization > Dynamic Lighting for both global and OMEN device settings. Compare foreground priority, controller order and instance counts. A process count is not evidence that a specific app owns the array. No automated service or priority changes are performed. Stop if unavailable. If available, use the [bounded manual test](DESKTOP_0.3.md) only when a physical trial is intended.

The CLI command `Victus.Cli.exe diagnose windows` also reports context without opening the array. `--probe` remains explicit. CLI identity belongs to the CLI process. A packaged GUI must inspect its own identity in its own diagnostics panel.

## What was observed

- One OMEN virtual endpoint, 0461:0001, Scene with four logical lamps. Global and matching device flags were on. The provider order was Windows first and OMEN second, consistent with the earlier [Settings inspection](OMEN_PRIORITY_STUDY.md).
- The Windows app extension catalog returned OMEN Light Studio. Its background process was running. The Light Studio helper was absent. A previous Victus GUI instance remained open during the WPF check. Its connection state was not established.
- The portable process had no package identity. In an observed foreground snapshot there were zero ready samples out of 54, zero sampled transitions and one availability event. Returning from minimize still displayed Unavailable. The event alone cannot establish that control was granted.
- The earlier positive WinForms run establishes that foreground access has occurred in this environment. Subsequent negative runs prevent attributing failure solely to focus, privilege, OMEN or lack of package identity. A comparison in a clean single-instance session would reduce one source of uncertainty. No application was stopped to force that condition.
- The context reader maps only known provider names and publishes no interface paths, package family identifiers or serial numbers. Registry order is an optional settings hint. [IsAvailable](https://learn.microsoft.com/en-us/uwp/api/windows.devices.lights.lamparray.isavailable) is specific to the calling process.

## Registration experiment

[Microsoft's Dynamic Lighting guidance](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray) distinguishes foreground access from ambient background participation. Background control requires package identity and a declared **com.microsoft.windows.lighting** app extension. User priority still applies. Administrator rights do not create an identity or grant this role.

A full x64 MSIX was selected for an isolated packaging test. It keeps manifest and binaries together and leaves the portable HP workflow unchanged. [External-location packages](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/grant-identity-to-nonpackaged-apps) are a possible alternative requiring matching executable identity metadata and deployment work. The lab manifest uses a placeholder publisher. It is not a release identity.

From the project root, after a normal Release build, run in PowerShell with a signed Windows SDK MakeAppx binary:

```powershell
.\packaging\Build-Lab.ps1 -MakeAppx 'C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\makeappx.exe'
```

Use -DesktopOutput to select a versioned output directory. The script expects the four 0.3.1 assemblies, generates package assets, packs with validation enabled, extracts the package and checks the executable and lighting extension. Local verification used Microsoft.Windows.SDK.BuildTools 10.0.26100.9457. The unsigned package stays in ignored packaging/bin. No proprietary HP components are included.

**Verified:** the package builds and its extension declaration survives extraction. **Unverified:** signing, installation, Windows Settings listing, provider selection, ownership, physical color response and persistence. No certificate, trust store, package registration, startup task or priority was changed. The lab app keeps the same foreground-only output policy and disables the portable HP elevation shortcut when packaged.

A future installed trial requires a selected publisher, matching trusted signing identity and explicit deployment approval. First verify package identity and extension discovery in the packaged process. Then compare Settings visibility and availability to the portable baseline under the same conditions. Do not equate package registration with hardware support. Keep the [animation safety gate](ANIMATION_SAFETY.md) closed.
