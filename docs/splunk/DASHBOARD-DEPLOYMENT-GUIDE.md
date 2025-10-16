# Make-It-Offline Dashboard Deployment Guide

## Dashboard Overview

The **Make-It-Offline Monitoring** dashboard is a comprehensive Dashboard Studio dashboard that provides real-time monitoring of your Make-It-Offline application.

### Dashboard Features

**12 Visualization Panels:**

1. **Application Health** - Real-time health status indicator
2. **Errors (Last 24h)** - Error count with red alert styling
3. **Downloads (Last 24h)** - Successful download count
4. **Avg Download Time** - Average download duration in seconds
5. **Active Machines** - Number of unique machines running the app
6. **Download Success Rate** - Percentage of successful downloads
7. **Log Activity Timeline** - Stacked area chart showing log levels over time
8. **Error Distribution** - Donut chart of error types
9. **Download Statistics** - Column chart comparing successful vs failed downloads
10. **Performance Metrics** - Line chart of average download response time
11. **Top Error Messages** - Bar chart of most frequent errors
12. **Recent Errors** - Table of last 20 error events

### Time Range Selector
Global time range picker (default: Last 24 hours) that applies to all panels.

## Deployment Methods

### Method 1: Manual Import via Splunk Web UI (Recommended)

1. **Open Splunk Web**: Navigate to `https://192.168.50.24:8000`

2. **Go to Dashboards**:
   - Click on **Dashboards** in the top menu
   - Or navigate to: **Search & Reporting → Dashboards**

3. **Create New Dashboard**:
   - Click **"Create New Dashboard"**
   - Select **"Dashboard Studio"** (NOT Classic Dashboard)
   - Name: `makeitoffline_monitoring`
   - Title: `Make-It-Offline Monitoring`
   - Description: `Comprehensive monitoring dashboard for Make-It-Offline application`
   - Click **"Create"**

4. **Import Dashboard JSON**:
   - Click the **"Source"** button (</> icon) in the top-right corner
   - Delete the default JSON content
   - Copy the entire contents of `makeitoffline_dashboard.json`
   - Paste it into the source editor
   - Click **"Back"** to return to the dashboard

5. **Save the Dashboard**:
   - Click **"Save"** in the top-right
   - The dashboard is now live!

6. **Access the Dashboard**:
   - URL: `https://192.168.50.24:8000/app/search/makeitoffline_monitoring`
   - Or: **Dashboards → Make-It-Offline Monitoring**

### Method 2: Using Splunk REST API (Advanced)

#### Prerequisites
- Splunk admin credentials
- `curl` or PowerShell installed
- REST API access to Splunk

#### Using curl (Linux/macOS/WSL)

```bash
cd f:/Code/Repos/Make-It-Offline/docs/splunk

# Read dashboard JSON
DASHBOARD_JSON=$(cat makeitoffline_dashboard.json)

# Deploy to Splunk
curl -k -u splunkadmin:YOUR_PASSWORD \
  -X POST "https://192.168.50.24:8089/servicesNS/admin/search/data/ui/views" \
  -d "name=makeitoffline_monitoring" \
  -d "eai:type=dashboards" \
  --data-urlencode "eai:data=$DASHBOARD_JSON"
```

#### Using PowerShell (Windows)

```powershell
# Run the deployment script
cd f:\Code\Repos\Make-It-Offline\docs\splunk
.\deploy_dashboard.ps1
```

**Note**: Update the credentials in `deploy_dashboard.ps1` if different from defaults.

### Method 3: Manual File Placement (Expert)

For direct file system access to Splunk:

1. **Locate Splunk App Directory**:
   ```
   E:\Program Files\Splunk\etc\apps\search\local\data\ui\views\
   ```

2. **Create Dashboard File**:
   - Create file: `makeitoffline_monitoring.xml`
   - Add Dashboard Studio XML wrapper:

```xml
<dashboard version="2" theme="dark">
  <label>Make-It-Offline Monitoring</label>
  <description>Comprehensive monitoring dashboard for Make-It-Offline application</description>
  <definition><![CDATA[
    <!-- Paste makeitoffline_dashboard.json content here -->
  ]]></definition>
</dashboard>
```

3. **Restart Splunk**:
   ```powershell
   & "E:\Program Files\Splunk\bin\splunk" restart
   ```

4. **Bump Splunk** (faster alternative):
   - Navigate to: **Settings → Server Controls**
   - Click **"Restart Splunk"** or **"Bump"**

## Verifying Deployment

### Check Dashboard Exists

1. **Via Splunk Web**:
   - Go to **Dashboards**
   - Look for **"Make-It-Offline Monitoring"**
   - Click to open

2. **Via Splunk MCP** (if available):
   ```javascript
   mcp__splunk-mcp-server__get_knowledge_objects(type: "views")
   // Look for "makeitoffline_monitoring" in results
   ```

3. **Via REST API**:
   ```bash
   curl -k -u splunkadmin:changeme \
     "https://192.168.50.24:8089/servicesNS/admin/search/data/ui/views/makeitoffline_monitoring"
   ```

### Verify Data is Flowing

1. **Check Recent Events**:
   ```spl
   index=main source="makeitoffline" earliest=-5m
   ```

2. **Test Dashboard Queries**:
   - Open the dashboard
   - All panels should populate with data
   - If panels show "No results found", generate test events (see below)

## Generating Test Data

If the dashboard is empty, generate sample log events:

```bash
# Send test events via HEC
curl -k https://192.168.50.24:8088/services/collector/event \
  -H "Authorization: Splunk 3f2ff2cd-be01-499d-80b3-a47ba28d489d" \
  -d '{"event": {"message": "Application started", "level": "Information", "application": "Make-It-Offline", "version": "0.1.0"}, "sourcetype": "_json", "source": "makeitoffline"}'

curl -k https://192.168.50.24:8088/services/collector/event \
  -H "Authorization: Splunk 3f2ff2cd-be01-499d-80b3-a47ba28d489d" \
  -d '{"event": {"message": "Download completed: Test Video", "level": "Information", "application": "Make-It-Offline", "video_title": "Test Video", "duration": 180}, "sourcetype": "_json", "source": "makeitoffline"}'

curl -k https://192.168.50.24:8088/services/collector/event \
  -H "Authorization: Splunk 3f2ff2cd-be01-499d-80b3-a47ba28d489d" \
  -d '{"event": {"message": "Download failed: Network error", "level": "Error", "application": "Make-It-Offline", "error_type": "NetworkException"}, "sourcetype": "_json", "source": "makeitoffline"}'
```

Or start Make-It-Offline with Splunk logging enabled (see [SPLUNK-INTEGRATION.md](../SPLUNK-INTEGRATION.md)).

## Troubleshooting

### Dashboard Not Appearing

**Issue**: Dashboard doesn't show up in the list

**Solutions**:
1. Verify you created a **Dashboard Studio** dashboard (not Classic)
2. Check permissions: Dashboard should be in `search` app with proper sharing
3. Restart Splunk or bump the app
4. Check Splunk logs: `index=_internal source=*splunkd.log* dashboard`

### No Data in Panels

**Issue**: Dashboard loads but all panels are empty

**Solutions**:
1. **Verify HEC is working**:
   ```bash
   curl -k https://192.168.50.24:8088/services/collector/event \
     -H "Authorization: Splunk 3f2ff2cd-be01-499d-80b3-a47ba28d489d" \
     -d '{"event": "test", "sourcetype": "_json", "source": "makeitoffline"}'
   ```

2. **Check if events are indexed**:
   ```spl
   index=main source="makeitoffline" earliest=-1h
   ```

3. **Verify Make-It-Offline is sending logs**:
   - Check `C:\Users\MEYWD\AppData\Local\Make-It-Offline\logs\` for Splunk connection messages
   - Ensure `Splunk.Enabled = true` in appsettings.json

4. **Check time range**: Expand the global time range to `-7d` or `-30d`

### Panel Query Errors

**Issue**: Individual panels show "Error in 'X' command"

**Solutions**:
1. Click on the panel
2. View the query in **"Inspect"** mode
3. Run the query manually in Splunk Search
4. Check for field name mismatches (e.g., `level` vs `Level`)

### Authentication Errors (REST API Deployment)

**Issue**: `401 Unauthorized` or `403 Forbidden`

**Solutions**:
1. Verify credentials are correct
2. Check user has `admin` role or `edit_view_dashboard` capability
3. Use basic authentication format: `username:password`
4. Verify Splunk management port (8089) is accessible

## Customizing the Dashboard

### Modifying Panels

1. **Edit via UI**:
   - Open dashboard
   - Click **"Edit"** button
   - Click any panel to modify
   - Adjust queries, visualizations, or styling
   - Click **"Save"**

2. **Edit via Source**:
   - Click **"Source"** button (</>)
   - Modify JSON directly
   - Update `dataSources`, `visualizations`, or `layout`
   - Click **"Back"** and **"Save"**

### Adding New Panels

Example: Add a "Total Videos Downloaded" panel:

```json
{
  "viz_total_videos": {
    "type": "splunk.singlevalue",
    "title": "Total Videos Downloaded",
    "dataSources": {
      "primary": "ds_total_videos"
    }
  }
}
```

Add corresponding data source:

```json
{
  "ds_total_videos": {
    "type": "ds.search",
    "options": {
      "query": "index=main source=\"makeitoffline\" \"Download completed\" | stats count"
    }
  }
}
```

Add to layout structure:

```json
{
  "item": "viz_total_videos",
  "type": "block",
  "position": { "x": 720, "y": 150, "w": 360, "h": 150 }
}
```

### Changing Time Range

Modify the default time range in the `inputs` section:

```json
{
  "input_global_trp": {
    "type": "input.timerange",
    "options": {
      "token": "global_time",
      "defaultValue": "-7d@d,now"  // Changed from -24h to -7d
    }
  }
}
```

### Adjusting Layout

Panels use absolute positioning. Each panel has:
- `x`: Horizontal position (pixels from left)
- `y`: Vertical position (pixels from top)
- `w`: Width (pixels)
- `h`: Height (pixels)

Dashboard canvas: `1440 x 1200` pixels (auto-scales to fit screen)

## Dashboard Maintenance

### Updating the Dashboard

1. Make changes to `makeitoffline_dashboard.json`
2. Re-deploy using one of the deployment methods above
3. Or edit directly in Splunk Web UI

### Version Control

The dashboard JSON is stored in the repository:
```
f:\Code\Repos\Make-It-Offline\docs\splunk\makeitoffline_dashboard.json
```

Commit changes to Git for version tracking.

### Performance Optimization

If dashboard loads slowly:

1. **Reduce time range**: Use `-1h` or `-6h` instead of `-24h`
2. **Add index to queries**: Ensure all queries start with `index=main`
3. **Use summary indexing**: Create scheduled searches to pre-compute stats
4. **Limit results**: Add `| head 100` to queries with large result sets

## Dashboard Screenshots

### Full Dashboard View
![Dashboard Overview](./screenshots/dashboard_overview.png)

### Key Metrics (Top Row)
![Key Metrics](./screenshots/metrics_row.png)

### Error Analysis
![Error Analysis](./screenshots/error_panels.png)

## Support

For issues or questions:

1. **Check Splunk logs**: `index=_internal source=*splunkd.log* dashboard`
2. **Review integration docs**: [SPLUNK-INTEGRATION.md](../SPLUNK-INTEGRATION.md)
3. **Open GitHub issue**: [Make-It-Offline Issues](https://github.com/meywd/Make-It-Offline/issues)

---

**Last Updated**: 2025-10-15
**Dashboard Version**: 1.0.0
**Splunk Version**: 10.0.1+
**Dashboard Studio**: Compatible
