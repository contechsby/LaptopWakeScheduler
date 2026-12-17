# Laptop Wake Scheduler — Windows x64 Portable Build

This project is configured to publish a **self-contained, single-file Windows x64 EXE**.
The destination laptop does **not** need the .NET SDK or .NET Runtime installed.

## Important build distinction

The EXE must be compiled on a Windows build machine (or Windows CI runner). This workspace does not have a Windows/.NET compiler, so this source package is not itself the compiled EXE.

## Build on a Windows 10/11 x64 build machine

1. Install the .NET 8 SDK on the **build machine only**.
2. Extract this ZIP.
3. Open PowerShell in the extracted folder.
4. Run:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Build-Windows-x64.ps1
```

The portable EXE is created at:

`bin\Release\net8.0-windows\win-x64\publish\LaptopWakeScheduler.exe`

Copy only `LaptopWakeScheduler.exe` to the destination Windows 10/11 x64 laptop. No .NET installation is required there.

## Build without installing the SDK locally

You can also use the included GitHub Actions workflow:
1. Push this project to a GitHub repository.
2. Open **Actions** → **Build Windows x64 portable EXE**.
3. Select **Run workflow**.
4. Download the `LaptopWakeScheduler-win-x64` artifact when the workflow succeeds.

GitHub's Windows runner installs/uses the SDK for compilation; the resulting EXE is self-contained.

## App capabilities

- One-time or daily schedule.
- Uses Windows Task Scheduler with `WakeToRun=true`.
- Task option to permit execution on battery.
- Remove the task created by this app.
- Can wake from Sleep and may wake from Hibernate if the laptop firmware/platform supports wake timers in that state.

## Hardware and Windows limitations

- Wake timers must be enabled in the Windows power plan.
- Hibernate wake is not guaranteed; it depends on firmware, chipset, and supported sleep states.
- The battery option prevents Task Scheduler from rejecting the task solely because the device is on battery. It cannot override firmware or platform restrictions.
- Some laptops only wake on AC power.
- It cannot power on a fully shut down laptop.
- Test the scheduled wake while plugged in first, then test on battery.

## Diagnostics

Run these commands in an elevated or ordinary terminal:

```powershell
powercfg /a
powercfg /waketimers
```

`powercfg /a` reports available sleep states. `powercfg /waketimers` reports currently registered wake timers.
