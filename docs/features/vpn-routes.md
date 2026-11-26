# VPN routes with Proton VPN

Assign a VPN gateway when adding a download or subscription. Different jobs can use different gateways at the same time. Make-It-Offline passes the selected address to its own yt-dlp process and leaves system routing and proxy settings alone.

## Set up one gateway per exit location

1. Download a separate WireGuard configuration from Proton for each exit location. Keep those files private since they contain your WireGuard keys. Make-It-Offline only needs the loopback gateway addresses. Follow Proton's instructions for multiple tunnels and check your plan's connection limit. [Proton WireGuard configurations](https://protonvpn.com/support/wireguard-configurations)
2. Install WireProxy for your platform. Create one WireProxy configuration per tunnel, with a distinct loopback port. For example, put this in `switzerland-proxy.conf` alongside the Proton configuration. [WireProxy setup](https://github.com/windtf/wireproxy#sample-config-file)

   ```ini
   WGConfig = switzerland.conf

   [Socks5]
   BindAddress = 127.0.0.1:1081
   ```

3. Start each instance with `wireproxy -c switzerland-proxy.conf` or the equivalent command for the other configuration. Bind the listeners to loopback and leave WireProxy's `TunnelDomains` unset so each gateway sends all its requests through its tunnel.
4. In Make-It-Offline, enter your endpoints under **Settings → VPN gateways** and save.

   ```text
   Switzerland=socks5h://127.0.0.1:1081
   United States=socks5h://127.0.0.1:1082
   ```

5. Select a **VPN route** when adding a URL, a group of URLs, or a subscription. Re-enter an existing subscription's URL in **Add Subscription** to change its route. **App default** uses the app's normal connection.

Queue entries retain the route name across retries and restarts. Subscription checks and downloads queued from those checks use the assigned route. If a video belongs to more than one auto-download subscription, an enabled channel takes precedence, followed by the first enabled playlist in database order.

Keep the gateway running while its jobs work. An assigned gateway that is missing or unreachable makes the job fail on that route. Routed downloads use yt-dlp's native HTTP and DASH support. Live streams and media that require a separate network downloader are outside this mode.
