# 0.3.2 experimental MSIX deployment

**Registration passed. LampArray access remained unavailable.** Windows accepted the elevated unsigned deployment and its update. The current account showed package status Ok, a Start entry and a matching lighting extension in the Windows app extension catalog. Other accounts were not individually tested.

## Installed trial on the reference laptop

The initial 0.3.2.0 build registered successfully but crashed on activation. Expanding diagnostics in the constructor started an asynchronous report before WPF had established its dispatcher context. The continuation failed Dispatcher.VerifyAccess. Revision 0.3.2.1 defers expansion to Loaded. The installed app then launched normally from its activation ID. The offline smoke test skips live diagnostics, so repeat installed activation after changes to startup.

| Observation | Result |
| --- | --- |
| Standard WPF process | Package identity present, OMEN and Victus extensions visible |
| Global and device background orders | Both enabled, Windows > OMEN > Victus |
| Foreground connection to OMEN 0461:0001 | Four logical lamps, reported 1 ms minimum interval, 0 ready samples out of the first 31 |
| After switching away and returning | Still unavailable, zero availability transitions, one WinRT event |
| Portable CLI after disconnect | 0/13 available, unchanged from before deployment. The portable process labels the third entry Other. |

The app was disconnected without sending a color. No service, controller priority, developer or trust settings were changed. Registration alone did not resolve access in this configuration. The order cannot establish which process owns the device. A separate controlled trial could temporarily put Victus first with owner approval, repeat the read-only checks and restore the original order. Physical output and animation safety remain unverified.

## Build and identity

Build the x64 Release solution as in the README. Use packaging/Build-Lab.ps1 with the Windows SDK MakeAppx path as described in the [previous study](CONTROLLER_0.3.1.md). Supply -DesktopOutput if using a versioned build folder. The 0.3.2 manifest uses the special unsigned test publisher OID documented by [Microsoft](https://learn.microsoft.com/en-us/windows/msix/package/unsigned-package). This creates a separate test identity. Never distribute it as a production release. The package contains only the project application, its three libraries and generated assets.

The [Windows lighting extension](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray) is declared as com.microsoft.windows.lighting. The packaged app starts on the Windows panel with diagnostics expanded. It does not open a device on launch. Output still requires foreground access and explicit confirmation. No background output loop is implemented.

## Deployment and verification

Windows requires an administrator for this unsigned executable package because installation affects all users. Confirm the scope before proceeding. No developer-mode change or trusted-root installation is part of this test. Use the reviewed local artifact only. The Windows 11 deployment command is Add-AppxPackage -Path <absolute-msix-path> -AllowUnsigned in elevated PowerShell.

1. In Windows PowerShell 5.1 as the intended user, run .\packaging\Check-Registration.ps1. Exit 3 means the package is absent, exit 4 means the expected extension was not found. The checker verifies the package version, manifest and actual app extension catalog separately.
2. Launch Victus RGB Controller Lab from Start, not the loose executable. Confirm package identity present and this package visible. Inspect Settings > Personalization > Dynamic Lighting > Background light control. Record listing and rank without changing them.
3. Click Connect in the active window. Record foreground, ready samples and events. Check after minimizing and restoring. Disconnect without sending colors. A package listing alone does not demonstrate control, physical response or safe animation rates.
4. For rollback, uninstall only Victus RGB Controller Lab through Windows Installed apps. Recheck registration for affected users. Do not remove OMEN software.

## Evidence

Local Debug and Release x64 builds passed 86 automatic tests each and both WPF smoke checks. MakeAppx packed and extracted the lab package successfully. The registration checker reported absence before deployment. The same catalog query found the existing OMEN extension in a positive control.

With no other Victus desktop process running, the portable CLI observed OMEN 0461:0001 connected and enabled, four logical lamps, zero available samples out of 13, and Windows before OMEN in both priority lists. No lighting commands were sent. This is a pre-install CLI baseline only. Foreground UI and package identity can change arbitration. The [owner-confirmed HP result](CONTROLLER_0.3.1.md) remains separate.
