# Victus RGB Controller

Experimental Windows x64 controller for HP Victus keyboard lighting. Independent project, unaffiliated with HP. MIT covers original code only. Install OMEN Light Studio separately. No HP libraries are distributed.

[0.3.2 MSIX deployment and registration checks](docs/MSIX_0.3.2.md) — Windows registered the controller. LampArray remained unavailable in the foreground.

**0.3.1 adds HP restart and Windows controller diagnostics.** The owner confirmed static color control in the 0.3 GUI with administrator privileges. LampArray remained unavailable with both privilege levels. The owner confirmed diagnostics and red and blue on the reference laptop. Earlier experiments verified static colors on a Victus 15-fa2xxx (BM1M3EA#ABZ) running Windows 11. The CLI currently accepts only the reviewed Light Studio 1.0.72.0 DLL and OneZoneWithNumpad. Local read-only testing reached the SDK but encountered access denied. Windows 10 and other models remain unverified.

## Build and test

On Windows install Visual Studio 2022 Build Tools with .NET desktop build tools and the .NET Framework 4.8 targeting pack. Run from the repository root in Developer PowerShell.

```powershell
msbuild Victus.sln /t:Rebuild /p:Configuration=Release /p:Platform=x64
.\Tests\bin\Release\Victus.Tests.exe
$cli = '.\Cli\bin\Release\Victus.Cli.exe'
& $cli help
& $cli diagnose --mock
& $cli set 12 34 56 --mock
```

Use Debug in place of Release for debug builds. The standalone tests use synthetic files and backends. An injected IOException exercises the error path. Check the final test count and exit code. No dotnet SDK or external test runner is required.

## Desktop app 0.3.2

After building, run:

```powershell
.\Desktop\bin\Release\Victus.Desktop.exe
```

For a failed HP support query on the reference machine, the portable build offers **Restart as administrator for HP**. Elevation does not resolve LampArray access. See [diagnostics and the unsigned MSIX experiment](docs/CONTROLLER_0.3.1.md).

Choose a static color and play a screen-only preview. For the Windows test, choose **LampArray · Test** and **Connect** with the window active. Wait for **Available**. Read the [manual test and recovery steps](docs/DESKTOP_0.3.md) before sending a color. Both physical paths require typing YES and clicking Send once. No animation reaches hardware.

## 0.2.1 advanced diagnostics

Run from the repository root in PowerShell on Windows 11.

```powershell
$cli = '.\Cli\bin\Release\Victus.Cli.exe'
& $cli diagnose windows
& $cli diagnose native
```

The first command enumerates enabled LampArray interfaces, checks for known OMEN processes and reads an optional global setting. For a single interface it checks device ancestry without opening the lamp array. The second checks the installed HP package against the offline review. Neither command sets colors.

For an explicit three-second availability check in a foreground terminal, run the following separately. Opening the sole array may temporarily change application priority. The probe refuses multiple interfaces and prints details for up to 16 logical lamps. It does not change settings or send lighting updates.

```powershell
& $cli diagnose windows --probe
```

Exit 0 means the diagnostic completed, even when Available=False. Exit 3 indicates missing devices or files, 4 ambiguity, 5 a changed build, 6 an unsupported API, 9 a refused open and 10 a runtime failure. These commands do not accept --sdk or --mock. See [measurements and limitations](docs/DIAGNOSTICS_0.2.1.md) and [OMEN runtime analysis](docs/OMEN_RUNTIME_REVIEW.md).

## 0.2 effect previews

Each command renders one cycle or transition using a simulated keyboard. No HP installation or elevated privileges are needed. Run in Windows Terminal for a color swatch. Consoles without virtual terminal support show hex codes. Redirected output contains one line per changed frame plus status messages.

```powershell
$cli = '.\Cli\bin\Release\Victus.Cli.exe'
& $cli preview rainbow 6
& $cli preview breathing 30 140 255 4
& $cli preview pulse 255 80 20 2
& $cli preview fade 255 0 0 0 0 255 5
```

The optional last number is the duration in whole seconds (1–30, default 4). Breathing and pulse take one RGB triple. Fade takes a start triple then an end triple. Press Ctrl+C to stop. Preview rejects hardware options. Physical control remains limited to explicit static colors. See the [animation safety review](docs/ANIMATION_SAFETY.md).

## Manual acceptance

Open an interactive Windows PowerShell console in the project root. Run one command at a time.

```powershell
$cli = '.\Cli\bin\Release\Victus.Cli.exe'
& $cli info
& $cli diagnose
```

If detection fails, stop before setting a color. For access errors check permissions. The owner may retry diagnostics in an administrator console if authorized. No automatic elevation occurs. To select a specific installed file, append `--sdk "C:\path\to\OmenFourZoneLighting.dll"` instead of using package discovery. The same hash check applies.

Proceed only if diagnostics succeed, report Compatible=True and the keyboard is on. Note the original color. Type YES for each individual request. Confirm red visually and wait at least five seconds before requesting blue. Stop on any failure, unexpected behavior or conflicting software. Restore the original color manually in OMEN when finished.

```powershell
& $cli set 255 0 0
& $cli set 0 0 255
```

Record keyboard type, SDK version, privilege level, exit codes and observed colors. A successful SDK return alone cannot establish physical acceptance. Never script a sequence. Persistence and endurance are unknown. Physical animations, brightness and power controls are disabled.

## Diagnostics

RGB channels accept decimal integers 0 through 255. Logs go to stderr with UTC time, exit code and total elapsed milliseconds. No automatic log files. Exit codes are 0 success, 2 syntax, 3 missing SDK, 4 ambiguous SDK, 5 invalid SDK, 6 unsupported, 7 busy or cooldown, 8 duplicate, 9 cancelled or refused, 10 runtime or SDK error.

See [technical evidence](docs/TECHNICAL.md), [roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [agent instructions](AGENTS.md).

## Windows lighting follow-up
A temporary foreground window obtained LampArray availability with OMEN running. No physical colors were sent in that experiment. See the [driver and priority study](docs/OMEN_PRIORITY_STUDY.md). Live animations remain disabled.
