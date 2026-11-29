# VPN routes with Proton VPN

Make-It-Offline can run separate userspace WireGuard tunnels through WireProxy and pass their local SOCKS5 addresses to its own yt-dlp processes. It does not change Windows system VPN, routing, or proxy settings. Different jobs can use different tunnels at the same time.

## Automatic Proton setup (experimental)

Open **Settings → Proton VPN servers → Automatic Proton setup**. Make-It-Offline opens a separate window in your default Chromium-based browser with an app-owned browser profile. Opera, Edge, Chrome, Chromium, Brave, Vivaldi, and Arc are supported when registered as the default. If no Windows default can be detected, the app looks for an installed Opera, Edge, Chrome, or Chromium browser. A default browser without Chromium automation, such as Firefox, produces a clear error instead of opening a different browser. Sign in to Proton there, including 2FA or CAPTCHA when requested.

After sign-in, the app reads the account's VPN tier and available servers, selects up to three eligible servers by Proton's recommendation score, creates persistent WireGuard certificates, and imports the resulting configs. Servers already imported are skipped. The browser closes when setup finishes.

This feature uses Proton's internal account API, matching the requests made by Proton's open-source web client, but that API is not a stable third-party interface and may change. Proton passwords and browser cookies are not written to Make-It-Offline settings; the browser controls its own profile and session. Folder import remains available as a fallback.

## Import Proton servers in bulk

1. Download the WireGuard configuration files you want from Proton and put them in one folder. Keep the files private because they contain WireGuard keys. Check your Proton plan's connection limit. [Proton WireGuard configurations](https://protonvpn.com/support/wireguard-configurations)
2. Open **Settings → Proton VPN servers → Import folder** and select that folder once.
3. Make-It-Offline validates and imports every `.conf` file in the folder, skips duplicates, assigns distinct loopback ports, and generates the WireProxy configurations. If WireProxy is missing, the app downloads the current release and verifies its SHA-256 digest before installing it locally.

The copied WireGuard files and generated proxy files stay in Make-It-Offline's local data folder. Settings store only route names, file identifiers, and loopback ports—not WireGuard keys. Imported servers start on demand and stop when the app shuts down. Use **Remove** beside an imported server to delete its route and private files.

Existing external loopback gateways can still be entered under **Advanced: manual external gateways**.

## Choose how jobs use the pool

The **VPN route** selector is available for the top-bar Add Download dialog, Add URL, Add Multiple, and Add Subscription.

- **App default** uses the automatic pool when gateways are configured. A job starts on a gateway selected from the pool and can try up to three gateways. It moves to another gateway when the tunnel cannot start or connect, or when YouTube reports an access/IP block, bot check, or rate limit. Other errors do not trigger server cycling. With no configured gateways, App default uses the normal connection.
- **Direct** bypasses the VPN pool.
- A **named server** pins the job to that route. It does not cycle to another server.

Queue items show their active server or Direct status. The job's terminal records the server and loopback endpoint used for each attempt and every server switch. Partial downloads can continue after a switch.

For subscriptions, a named route is used for subscription checks and jobs queued by that subscription. Jobs queued with **App default** join the automatic pool when they run. Re-enter an existing subscription's URL in **Add Subscription** to change its route.

Routed downloads use yt-dlp's native HTTP and DASH support. Live streams and media that require a separate network downloader are outside this mode. [WireProxy documentation](https://github.com/windtf/wireproxy)
