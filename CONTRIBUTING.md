# Building WiFiPilot

Use a Windows x64 PC with .NET Framework 4.8. Download and extract the source ZIP, open Command Prompt in the folder containing build.cmd and run the following commands.

```bat
build.cmd test
bin\WiFiPilot.exe
```

The first command builds the executable and runs the offline checks. The second opens the dashboard. No external NuGet packages are required. The build embeds the interface and MIT license. Only the executable is needed at runtime.

## Where to make a change

| File | Responsibility |
| --- | --- |
| [Window.xaml](Window.xaml) | Dashboard layout, labels, colors and help text |
| [App.cs](App.cs) | Button handlers, consent prompt, in-memory comparison and result display |
| [Radio.cs](Radio.cs) | Windows Native Wi-Fi calls and temporary band requests |
| [Test.cs](Test.cs) | Timing, adaptive speed samples, median, variation and diagnosis |
| [Checks.cs](Checks.cs) | Offline examples, assertions, screenshot rendering and optional live checks |
| [build.cmd](build.cmd) | Windows compiler commands |

Follow a speed test from Execute in App.cs to Test.Run in Test.cs. Measure runs a warm-up and three rounds. Each Round times two requests together. Result.Diagnose chooses advice, and App.Results updates the window.

## Before opening a pull request

1. Make one focused change. For diagnosis rules, add a fictional case to Checks.cs.
2. Run `build.cmd test`. Inspect the example preview in bin. Keep generated binaries out of commits.
3. Optional on your own Wi-Fi only, run `bin\Checks.exe live`. This uses internet data as described in [Privacy](PRIVACY.md). It does not request a band switch.
4. Describe the change and how you tested it. Share only fictional or redacted examples. Never include credentials, personal network details or private logs.
