# 0.3.2 experimental MSIX deployment

**Prepared and validated. Installation and the packaged LampArray comparison are pending.** The current user has no VictusRGB.ControllerLab package. No signing key, trust setting, service, developer option or controller priority was changed.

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
