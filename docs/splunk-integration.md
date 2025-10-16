# Splunk Integration Guide

This guide explains how to configure and use Splunk HTTP Event Collector (HEC) integration for centralized logging in Make-It-Offline.

## Overview

Make-It-Offline supports dual logging to both local files and Splunk simultaneously:

- **File Logging**: Always enabled, writes to `%LocalAppData%/Make-It-Offline/logs/`
- **Splunk Logging**: Optional, sends structured logs to Splunk via HTTP Event Collector

## Features

- **Dual Logging**: Both file and Splunk logging work simultaneously
- **Graceful Degradation**: If Splunk is unavailable, file logging continues
- **Batching**: Events are batched for optimal network performance (100 events per batch, 2-second interval)
- **Rich Metadata**: Logs include Application name, Version, Machine name, Thread ID, Environment
- **Configurable Log Levels**: Set minimum log levels independently for file and Splunk
- **Flexible Configuration**: Configure via UI, JSON file, or environment variables
- **SSL Options**: Skip certificate validation for testing environments

## Prerequisites

1. **Splunk Enterprise or Splunk Cloud** with HTTP Event Collector (HEC) enabled
2. **HEC Token** created in Splunk
3. **Network Access** to Splunk instance from the application

## Setting Up Splunk HTTP Event Collector

### 1. Enable HTTP Event Collector in Splunk

```bash
# Via Splunk Web UI:
Settings > Data Inputs > HTTP Event Collector > Global Settings
- Enable: All tokens (ON)
- Default Source Type: _json
- Default Index: main (or your preferred index)

# Via CLI:
$SPLUNK_HOME/bin/splunk http-event-collector enable -uri https://localhost:8089
```

### 2. Create a New HEC Token

```bash
# Via Splunk Web UI:
Settings > Data Inputs > HTTP Event Collector > New Token
- Name: make-it-offline
- Source name override: makeitoffline
- Index: main (or create a dedicated index)
- Copy the token value

# Via CLI:
$SPLUNK_HOME/bin/splunk http-event-collector create make-it-offline \
  -uri https://localhost:8089 \
  -description "Make-It-Offline application logs" \
  -index main
```

### 3. Test HEC Endpoint

```bash
curl -k https://your-splunk-host:8088/services/collector/event \
  -H "Authorization: Splunk YOUR_HEC_TOKEN" \
  -d '{"event": "test event", "sourcetype": "_json"}'
```

Expected response:
```json
{"text":"Success","code":0}
```

## Configuration Methods

### Method 1: UI Configuration (Recommended)

1. Launch Make-It-Offline
2. Navigate to **Settings** (gear icon or menu)
3. Scroll to **Splunk Logging (Advanced)** section
4. Check **Enable Splunk logging**
5. Fill in the following fields:

   - **Splunk HEC URL**: `https://your-splunk-host:8088`
   - **HEC Token**: Your HEC token from Splunk
   - **Index**: `main` (or your custom index)
   - **Source**: `makeitoffline` (default)
   - **Minimum Log Level**: `Information` (recommended)
   - **Skip SSL certificate validation**: Only check for testing with self-signed certs

6. Click **Save Changes**
7. Restart the application

### Method 2: JSON Configuration

Edit or create `%LocalAppData%/Make-It-Offline/appsettings.json`:

```json
{
  "DownloadFolder": "C:\\Users\\YourName\\Videos\\Make-It-Offline",
  "MaxConcurrentDownloads": 3,
  "PreferredQuality": "best",
  "AutomaticallyDownloadSubtitles": false,
  "DarkMode": true,
  "YtDlpPath": "yt-dlp",
  "FFmpegPath": "ffmpeg",
  "SubscriptionPollingIntervalMinutes": 30,
  "LogLevel": "Information",
  "Splunk": {
    "Enabled": true,
    "Host": "https://splunk.example.com:8088",
    "Token": "YOUR_HEC_TOKEN_HERE",
    "Index": "main",
    "Source": "makeitoffline",
    "SourceType": "_json",
    "BatchSizeLimit": 100,
    "BatchIntervalSeconds": 2,
    "MinimumLevel": "Information",
    "SkipCertificateValidation": false
  }
}
```

### Method 3: Environment Variables

Set the following environment variables:

```bash
# Linux/macOS
export MAKEITOFFLINE_SPLUNK_ENABLED=true
export MAKEITOFFLINE_SPLUNK_HOST=https://splunk.example.com:8088
export MAKEITOFFLINE_SPLUNK_TOKEN=your_hec_token_here
export MAKEITOFFLINE_SPLUNK_INDEX=main
export MAKEITOFFLINE_SPLUNK_SOURCE=makeitoffline
export MAKEITOFFLINE_SPLUNK_SOURCETYPE=_json
export MAKEITOFFLINE_SPLUNK_SKIP_CERT_VALIDATION=false

# Windows PowerShell
$env:MAKEITOFFLINE_SPLUNK_ENABLED="true"
$env:MAKEITOFFLINE_SPLUNK_HOST="https://splunk.example.com:8088"
$env:MAKEITOFFLINE_SPLUNK_TOKEN="your_hec_token_here"
$env:MAKEITOFFLINE_SPLUNK_INDEX="main"
$env:MAKEITOFFLINE_SPLUNK_SOURCE="makeitoffline"
$env:MAKEITOFFLINE_SPLUNK_SOURCETYPE="_json"
$env:MAKEITOFFLINE_SPLUNK_SKIP_CERT_VALIDATION="false"

# Windows Command Prompt
set MAKEITOFFLINE_SPLUNK_ENABLED=true
set MAKEITOFFLINE_SPLUNK_HOST=https://splunk.example.com:8088
set MAKEITOFFLINE_SPLUNK_TOKEN=your_hec_token_here
set MAKEITOFFLINE_SPLUNK_INDEX=main
```

## Configuration Options

| Option | Description | Default | Required |
|--------|-------------|---------|----------|
| `Enabled` | Enable/disable Splunk logging | `false` | Yes |
| `Host` | Splunk HEC endpoint URL | `https://127.0.0.1:8088` | Yes |
| `Token` | HEC authentication token | (empty) | Yes |
| `Index` | Splunk index name | `main` | Yes |
| `Source` | Source identifier for events | `makeitoffline` | No |
| `SourceType` | Splunk source type | `_json` | No |
| `BatchSizeLimit` | Events per batch | `100` | No |
| `BatchIntervalSeconds` | Batch interval | `2` | No |
| `MinimumLevel` | Minimum log level for Splunk | `Information` | No |
| `SkipCertificateValidation` | Skip SSL validation (testing only) | `false` | No |

### Log Levels

Available log levels (from most to least verbose):

1. **Debug**: Detailed diagnostic information (development only)
2. **Verbose**: Very detailed information (rarely used)
3. **Information**: General informational messages (recommended default)
4. **Warning**: Warning messages for non-critical issues
5. **Error**: Error messages with stack traces
6. **Fatal**: Critical errors that cause application failure

## Log Event Structure

Logs sent to Splunk include the following fields:

```json
{
  "event": {
    "Timestamp": "2025-10-15T10:30:45.123Z",
    "Level": "Information",
    "MessageTemplate": "Download completed: {VideoTitle}",
    "Message": "Download completed: Amazing Video Tutorial",
    "Properties": {
      "VideoTitle": "Amazing Video Tutorial",
      "Application": "Make-It-Offline",
      "Version": "0.1.0",
      "MachineName": "DESKTOP-ABC123",
      "ThreadId": 42,
      "EnvironmentName": "Production"
    }
  },
  "source": "makeitoffline",
  "sourcetype": "_json",
  "index": "main"
}
```

## Splunk Search Examples

### View All Make-It-Offline Logs

```spl
index=main source=makeitoffline
| sort - _time
```

### View Errors Only

```spl
index=main source=makeitoffline Level=Error OR Level=Fatal
| table _time, Message, Exception
```

### Download Statistics

```spl
index=main source=makeitoffline "Download completed"
| timechart count by Level
```

### Application Performance

```spl
index=main source=makeitoffline
| stats count by Level
| eval percentage=round((count/sum(count))*100, 2)
```

### Machine-Specific Logs

```spl
index=main source=makeitoffline MachineName="YOUR-MACHINE"
| table _time, Level, Message
```

### Thread Analysis

```spl
index=main source=makeitoffline
| stats count by ThreadId
| sort - count
```

## Troubleshooting

### Logs Not Appearing in Splunk

1. **Check HEC Token**
   ```bash
   # Verify token is valid
   curl -k https://your-splunk-host:8088/services/collector/event \
     -H "Authorization: Splunk YOUR_TOKEN" \
     -d '{"event": "test"}'
   ```

2. **Verify Network Connectivity**
   ```bash
   # Test connection to Splunk
   telnet your-splunk-host 8088
   # or
   nc -zv your-splunk-host 8088
   ```

3. **Check Application Logs**
   - View local logs: `%LocalAppData%/Make-It-Offline/logs/`
   - Look for Splunk configuration messages:
     ```
     Serilog configured with Splunk sink. Host: https://..., Index: main
     ```

4. **Check Splunk HEC Status**
   ```bash
   # Via Splunk Web UI:
   Settings > Data Inputs > HTTP Event Collector > Global Settings
   # Ensure "All tokens" is enabled
   ```

5. **Verify Index Exists**
   ```bash
   # In Splunk Search:
   | eventcount summarize=false index=main
   ```

### SSL Certificate Errors

If you see SSL certificate validation errors:

**Option 1: Install Splunk CA Certificate (Recommended)**
1. Export Splunk CA certificate
2. Install it in the system trust store

**Option 2: Skip Validation (Testing Only)**
1. Enable `SkipCertificateValidation` in settings
2. **WARNING**: Only use in development/testing environments

### Performance Issues

If Splunk logging impacts performance:

1. **Increase Batch Size**
   ```json
   "BatchSizeLimit": 200,
   "BatchIntervalSeconds": 5
   ```

2. **Raise Minimum Log Level**
   ```json
   "MinimumLevel": "Warning"
   ```

3. **Disable Splunk Temporarily**
   ```json
   "Enabled": false
   ```

### Token Expired or Invalid

Symptoms:
- Logs: `Failed to configure Splunk logging`
- HTTP 401 or 403 responses

Solution:
1. Regenerate HEC token in Splunk
2. Update token in appsettings.json or UI
3. Restart application

## Security Best Practices

### 1. Protect HEC Tokens

- **Never commit tokens to version control**
- Store tokens in environment variables or secure configuration
- Use different tokens for development, staging, and production
- Rotate tokens regularly (every 90 days)

### 2. Use HTTPS

- Always use HTTPS for HEC endpoint (`https://` not `http://`)
- Install valid SSL certificates (don't skip validation in production)

### 3. Restrict Token Permissions

In Splunk, configure HEC token with minimal permissions:
- Enable only required indexes
- Use dedicated index for application logs
- Set source type restrictions

### 4. Network Security

- Use firewall rules to restrict HEC access
- Consider VPN or private network for Splunk communication
- Monitor HEC access logs for suspicious activity

### 5. Log Sanitization

- Avoid logging sensitive information (passwords, tokens, PII)
- Review log output before enabling Splunk integration
- Use structured logging to control what gets logged

## Example Dashboards

### 1. Application Health Dashboard

```xml
<dashboard>
  <label>Make-It-Offline Health</label>
  <row>
    <panel>
      <title>Log Levels (Last 24h)</title>
      <chart>
        <search>
          <query>
            index=main source=makeitoffline earliest=-24h
            | timechart count by Level
          </query>
        </search>
        <option name="charting.chart">column</option>
      </chart>
    </panel>
  </row>
  <row>
    <panel>
      <title>Recent Errors</title>
      <table>
        <search>
          <query>
            index=main source=makeitoffline Level=Error OR Level=Fatal
            | table _time, MachineName, Message, Exception
            | head 10
          </query>
        </search>
      </table>
    </panel>
  </row>
</dashboard>
```

### 2. Download Performance Dashboard

```xml
<dashboard>
  <label>Download Performance</label>
  <row>
    <panel>
      <title>Downloads by Status</title>
      <chart>
        <search>
          <query>
            index=main source=makeitoffline "Download"
            | rex field=Message "Download (?&lt;status&gt;\w+)"
            | stats count by status
          </query>
        </search>
        <option name="charting.chart">pie</option>
      </chart>
    </panel>
  </row>
</dashboard>
```

## Monitoring Alerts

### Alert: High Error Rate

```spl
index=main source=makeitoffline Level=Error OR Level=Fatal
| bucket _time span=5m
| stats count by _time
| where count > 10
```

Trigger: Alert when more than 10 errors in 5 minutes

### Alert: Application Down

```spl
index=main source=makeitoffline
| bucket _time span=5m
| stats count by _time
| where count = 0
```

Trigger: Alert when no logs received for 5 minutes

## Integration with Splunk Apps

### Splunk App for Infrastructure (SAI)

Make-It-Offline logs integrate seamlessly with SAI:
1. Install SAI from Splunkbase
2. Configure data input to use your index
3. View application health metrics

### Splunk Enterprise Security (ES)

For security monitoring:
1. Create notable events for authentication failures
2. Monitor download patterns for anomalies
3. Track application errors

## Performance Impact

Splunk logging has minimal performance impact:

- **CPU**: < 1% additional CPU usage
- **Memory**: ~5-10 MB for buffering
- **Network**: Batched HTTP requests (100 events per 2 seconds)
- **Latency**: Non-blocking async logging

File logging always continues even if Splunk is unavailable.

## FAQ

**Q: Can I use Splunk Cloud?**
A: Yes, Splunk Cloud is fully supported. Use your Splunk Cloud HEC endpoint URL.

**Q: What happens if Splunk is down?**
A: File logging continues normally. Splunk events are lost (not queued for retry).

**Q: Can I log to multiple Splunk instances?**
A: Not currently supported. You can forward logs from one Splunk instance to another.

**Q: How much Splunk license does this consume?**
A: Depends on log volume. Typical usage: 100-500 MB/day per machine at Information level.

**Q: Can I filter what gets sent to Splunk?**
A: Yes, use the `MinimumLevel` setting to control verbosity.

**Q: Does this work with Splunk Free?**
A: Yes, but Splunk Free has a 500 MB/day index limit.

## Support

For issues with Splunk integration:

1. Check local logs: `%LocalAppData%/Make-It-Offline/logs/`
2. Review this documentation
3. Verify Splunk HEC configuration
4. Open an issue on GitHub: https://github.com/yourusername/Make-It-Offline/issues

## References

- [Splunk HTTP Event Collector Documentation](https://docs.splunk.com/Documentation/Splunk/latest/Data/UsetheHTTPEventCollector)
- [Serilog.Sinks.Splunk Documentation](https://github.com/serilog/serilog-sinks-splunk)
- [Serilog Best Practices](https://github.com/serilog/serilog/wiki/Configuration-Basics)
