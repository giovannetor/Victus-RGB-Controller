# Victus RGB Controller

Experimental Windows x64 controller for HP Victus keyboard lighting. Independent project, unaffiliated with HP. MIT covers original code only. Install OMEN Light Studio separately. No HP libraries are distributed.

**0.2 adds simulated effect previews. 0.1 passed physical acceptance.** The owner confirmed diagnostics and red and blue on the reference laptop. Earlier experiments verified static colors on a Victus 15-fa2xxx (BM1M3EA#ABZ) running Windows 11. The CLI currently accepts only the reviewed Light Studio 1.0.72.0 DLL and OneZoneWithNumpad. Local read-only testing reached the SDK but encountered access denied. Windows 10 and other models remain unverified.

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
