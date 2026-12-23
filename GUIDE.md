## Start

Use a 64-bit Windows 10 or 11 PC with .NET Framework 4.8, a working Wi-Fi adapter and one active wireless connection. Windows may require location access to return Wi-Fi information. WiFiPilot cannot override Windows or organization policies. The beta executable is unsigned. Use a trusted copy or build from the source you reviewed. Leave system protections enabled.

1. Join your Wi-Fi using Windows. Open WiFiPilot.exe. Select **Refresh** after moving rooms or changing networks. **Show name** displays your current network name locally.
2. For a free local check, select **Local test**. This samples the router without using the public speed service.
3. For internet estimates, pause other transfers and disconnect Ethernet. Optionally enter the advertised download speed in Mbps. Select **Run speed test**. Each full test uses up to 49 MB plus overhead. Avoid testing on limited data unless you accept that usage.
4. Try another room on the same network. The previous successful internet result appears after the next comparable test. Use repeated readings. The window keeps no permanent history.
5. For supported home networks, pick a visible alternative band and confirm. Switching can interrupt calls. Choose **Automatic** to let Windows select again. If needed, reconnect through Windows. A switch is a request, and the adapter may reject it or roam back.

## Is it my laptop?

Read **Diagnosis** beside your speeds. **Try this first** gives one practical next step. Select the numbers or advice and press Ctrl + C together to copy them. Amber highlights a reading worth checking. Select **What do these numbers mean?** for help with the table.

- **Weak signal** means the Windows reading was below 45%. Try a different room. The app recommends 2.4 GHz for weak coverage only if the saved profile allows it and that signal is at least 10 percentage points stronger.
- **Uneven router replies** mean the laptop saw delays reaching the router. Try a second local test beside the router. This alone cannot identify a hardware problem.
- **Slow internet with steady router replies** calls for another test after pausing large downloads. If several devices stay slow near the router, contact your provider with the readings.

For a complete speed test on a stable connection, expand **Compare with a phone**. Turn mobile data off, use the same Wi-Fi band and location and test one device at a time. Enter the phone’s download speed in Mbps. The app does not connect to your phone. If one result is below 75% of the other, it suggests checking the slower device. Repeat twice using the same test service when possible. Device capabilities and different test methods can affect the result.

The plan field updates the last speed diagnosis immediately. The previous download change is the current result minus the previous comparable result in Mbps. A positive number means a faster download. If the network changes or another route could affect the reading, the app avoids comparing it with the plan or phone. Each new test clears the phone entry.

## Interpret the numbers

Link rates describe the laptop-to-access-point connection. The larger download and upload numbers measure separate HTTPS transfers, including connection setup. Mbps means megabits per second. MB/s means megabytes per second. Short tests can overestimate or underestimate sustained speeds. They do not verify a provider's speed limit. Each direction starts with a 0.5 MB warm-up, then runs three measured rounds. Each round uses two simultaneous transfers totalling 0.25 to 8 MB, sized from the previous rate to target roughly 1.6 seconds. The app divides combined payload bits by elapsed wall time including request and response overhead. The upload uses zero-filled bytes. The cards show the median and range. Hover over each range to see all three samples.

If the difference between the highest and lowest sample exceeds 30% of the median in either direction, the app flags variation and skips comparisons. This is a consistency check, not an accuracy guarantee. Missing rounds suppress that direction’s result. A detected connection change suppresses both. Fast lines may need longer tests. Network compression, proxies, VPNs, Wi-Fi changes and background activity can affect the result.

Delay is the round trip in milliseconds. Jitter is the average absolute difference between consecutive successful ping times. Loss shows unanswered pings out of 20. Some routers and networks filter ping even when transfers work. An unavailable test is shown as a dash. Band changes are sampled, so a short switch between samples can be missed.

The built-in diagnosis uses simple rules. Examples include signal below 45%, average local delay above 30 ms, or two or more missed pings. These are troubleshooting suggestions. They cannot prove a hardware fault or a provider issue. Compare in the same room and at similar times. The tool cannot extend the physical range of a router.

## Compatibility

- The active wireless connection is read through Windows Native Wi-Fi. No fixed network name, brand or hardware address is required.
- Band buttons target visible radios under the same network name on a saved, supported WPA2/WPA3 Personal profile. Windows performs authentication. A shared name alone does not prove two radios belong to one router. Use switching only on your own trusted network.
- Other profiles can still run diagnostics when Windows exposes the connection. Enterprise, open and unsupported profiles have switching disabled. For separate names, connect to the desired network in Windows. No dedicated 6 GHz switching or multi-link controls.
- No provider login, speed restriction changes or router configuration. Devices with multiple active Wi-Fi adapters, blocked Wi-Fi APIs or a missing Windows WLAN service may be unable to run tests. Public ping and router delay use IPv4. Other route detection is best effort.

## Build and test

From a Windows Command Prompt in this directory, run `build.cmd test`. This compiles the application and runs the offline checks, including a sample screen with fictional readings, in bin. The build uses the Windows .NET Framework C# compiler and WPF, without downloading packages. Run `bin\WiFiPilot.exe` to use the app. The application needs no adjacent source or script files.

Developers may run `bin\Checks.exe live` on their own network for a local and internet test. This sends the same test traffic as the app. The offline and live test suites never request band switches.

See [Privacy and security](PRIVACY.md) for data flow and limitations. See [Contributing](CONTRIBUTING.md) for the code map and testing steps.

