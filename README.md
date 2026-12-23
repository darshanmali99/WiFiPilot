# WiFiPilot

**Wi-Fi works beside the router but slows down at your desk?** Compare both spots on a Windows laptop. WiFiPilot measures the delay to your router separately from internet speed and suggests what to try first.

## [⬇ Download WiFiPilot.exe for Windows](https://github.com/darshanmali99/WiFiPilot/releases/download/v0.3.0-beta/WiFiPilot.exe)

**Free · Windows 10/11 x64 · Portable beta 0.3 · MIT**

[Release files and checksum](https://github.com/darshanmali99/WiFiPilot/releases/tag/v0.3.0-beta)  ·  [User guide](GUIDE.md)  ·  [Privacy](PRIVACY.md)  ·  [Source ZIP](https://github.com/darshanmali99/WiFiPilot/archive/refs/heads/main.zip)

The 0.3.1 band selection fix is available in the source ZIP. The downloadable executable above is still 0.3.0 until the updated release is uploaded.

Download the single **WiFiPilot.exe** file and open it from Downloads. No installer, account, subscription or router password required. Requires .NET Framework 4.8. This beta is unsigned, so Windows may show a warning. Keep Windows protections on. If blocked, use the [build instructions](CONTRIBUTING.md) or ask your administrator.

![WiFiPilot showing separate download and upload ranges, reply times and a suggested next step. Sample data only.](preview.png)

*Example screen with simulated results.*

## Try a two-room test

1. **Beside your router**, select **Local test**. This checks Wi-Fi without running an internet speed test.
2. **At your desk**, select **Refresh** and repeat. If the router takes much longer to reply here, try moving into the open or testing 2.4 GHz.
3. **In the same spot**, pause downloads and select **Run speed test**. Read **Try this first**. If the laptop alone feels slow, expand **Compare with a phone** and enter a phone test result from the same band and location.

Each internet test uses up to **49 MB plus overhead**. Cloudflare sees your public IP. Your Wi-Fi name is hidden by default. Results stay in memory until you close the app.

## What the results can tell you

| What you see | What to try |
| --- | --- |
| Strong signal but slow downloads | Try 5 GHz if available and repeat in the same spot. |
| The fastest and slowest rounds are far apart | Pause background transfers. Compare the range across another run. |
| Your laptop is consistently slower than your phone | Check which apps are using the network in Task Manager. |
| Both devices are slow near the router | Test over Ethernet if possible before contacting your provider. |

Speeds are estimates from three rounds in each direction. WiFiPilot shows the middle result and the range. A single test cannot prove a laptop fault or an internet provider problem.

**Band switching is optional.** It works with saved WPA, WPA2 or WPA3 Personal profiles sharing one Wi-Fi name. You confirm each switch. It can briefly disconnect the laptop. Windows may switch back. WiFiPilot leaves router settings alone. If the buttons are disabled, read the reason shown in the Band selection panel. Separate Wi-Fi names must be selected in Windows.

## Help improve WiFiPilot

If WiFiPilot helped you find a better spot or band, **star this repository** to help others discover it.

[Report a problem](https://github.com/darshanmali99/WiFiPilot/issues/new) or [contribute a fix](CONTRIBUTING.md). Include the Windows version and what happened. Leave out passwords, addresses, Wi-Fi names and device identifiers.

Released under the [MIT License](LICENSE).
