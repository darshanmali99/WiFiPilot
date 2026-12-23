# Privacy and security

## On the PC

The app uses Windows Wi-Fi APIs to read the active adapter, network name and profile name, radio addresses, available same-name bands, security type, signal, link rates and gateway address. These values stay in application memory. WiFiPilot does not request Wi-Fi passwords, router credentials, saved profile XML, browser history, location coordinates or personal files. Windows itself may use location services to provide Wi-Fi information.

The name is hidden by default. The optional plan and phone speeds are processed on this computer only. Entering a phone speed does not contact the phone. If you copy results, your Windows clipboard settings apply. Hide it before sharing screenshots. The app has no results database, analytics SDK, background service, scheduled scans, auto-update, or remote administration. WiFiPilot writes no test history. Windows or network providers may keep their own logs.

## Network traffic

Opening and refreshing the app uses Windows wireless discovery. Local test sends 20 ICMP echo requests to the current Wi-Fi IPv4 gateway. The optional speed test adds 20 pings to Cloudflare at 1.1.1.1 and HTTPS requests to speed.cloudflare.com. Download requests use a random cache-busting value. The upload consists only of zero-filled buffers (up to 24.5 MB per direction including the warm-up). The app does not submit Wi-Fi names, addresses of local radios, passwords, plan values or a results report. Cloudflare receives network metadata including your public IP. Your normal Windows routes, proxy and DNS settings apply. The app does not disable TLS validation or follow redirects.

Cloudflare documents the endpoints in [its speed test project](https://github.com/cloudflare/speedtest). Review [Cloudflare's privacy policy](https://www.cloudflare.com/privacypolicy/) before testing. This independent beta uses its own transfer timings.

## Switching

Switching is off until the person using the app clicks a band and confirms locally. No permission from the developer is needed. Windows authenticates with the current saved profile. WiFiPilot rechecks the active network and band availability, requests the change, then checks the observed band. It does not create profiles or write router settings. If a connection drops, Windows may reconnect automatically or require manual reconnection. Use on trusted networks only.

## Sharing issues

Share only a description of the issue, Windows version and app version. Remove network names, IP addresses, hardware identifiers and account details from screenshots. Do not send passwords or raw network dumps.
