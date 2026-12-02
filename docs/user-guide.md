# Make-It-Offline User Guide

## Table of Contents

1. [Getting Started](#getting-started)
2. [Downloading Videos](#downloading-videos)
3. [Managing Your Queue](#managing-your-queue)
4. [Download Profiles](#download-profiles)
5. [Search & Library](#search--library)
6. [Subscriptions](#subscriptions)
7. [Settings & Configuration](#settings--configuration)
8. [Keyboard Shortcuts](#keyboard-shortcuts)
9. [Tips & Tricks](#tips--tricks)
10. [Troubleshooting](#troubleshooting)

---

## Getting Started

### System Requirements

- **Operating System**: Windows 10/11, macOS 11+, Linux (Ubuntu 20.04+)
- **Memory**: Minimum 4GB RAM (8GB recommended)
- **Storage**: 500MB for application + space for downloads
- **Internet**: Broadband connection for downloading videos
- **.NET Runtime**: .NET 9.0 (included with installer)

### Installation

#### Windows
1. Download `MakeItOffline-win-x64.zip` from [Releases](https://github.com/meywd/Make-It-Offline/releases)
2. Extract to your preferred location (e.g., `C:\Program Files\MakeItOffline`)
3. Run `MakeItOffline.exe`
4. Optional: Create desktop shortcut

#### macOS (Apple Silicon)
1. Download `MakeItOffline-macOS-arm64.tar.gz` from Releases (Intel Macs are not supported)
2. Extract the archive
3. Move `MakeItOffline.app` to Applications folder
4. Right-click and select "Open" (first time only)

#### Linux
```bash
# Download and extract
wget https://github.com/meywd/Make-It-Offline/releases/latest/download/MakeItOffline-linux-x64.tar.gz
tar -xzf MakeItOffline-linux-x64.tar.gz
cd MakeItOffline

# Make executable and run
chmod +x MakeItOffline
./MakeItOffline
```

### First Launch Configuration

When you first launch Make-It-Offline, you'll need to configure a few essential settings:

#### 1. Configure yt-dlp
Make-It-Offline uses yt-dlp as its download engine. You have two options:

**Option A: Use System yt-dlp**
- Install yt-dlp globally: `pip install yt-dlp` or download from [yt-dlp releases](https://github.com/yt-dlp/yt-dlp/releases)
- Leave the path field as `yt-dlp` (default)

**Option B: Specify Custom Path**
- Download yt-dlp executable
- Go to Settings → Download Engine
- Click "Browse" and select the yt-dlp executable
- Click "Test" to verify it works

#### 2. Set Download Folder
- Go to Settings → General
- Click "Browse" next to "Download Folder"
- Select where you want videos saved
- Subdirectories will be created based on your organization settings

#### 3. Choose Default Quality
- Go to Settings → Download Profiles
- Select your preferred default profile:
  - **Best Quality**: Maximum available quality
  - **1080p HD**: Full HD videos
  - **720p HD**: Standard HD, good balance
  - **Audio Only**: Extract audio only (MP3/M4A)
- Click "Set as Default"

---

## Downloading Videos

### Adding Downloads

#### Method 1: Add Download Button
1. Click the **"Add Download"** button in the toolbar (or press `Ctrl+N`)
2. Paste the video URL
3. Select quality profile (optional)
4. Choose destination folder (optional)
5. Click "Download"

#### Method 2: Paste from Clipboard
- Copy a video URL
- Press `Ctrl+Shift+V` to add from clipboard automatically

#### Method 3: Batch Add
1. Click "Add Download" → "Batch Add"
2. Paste multiple URLs (one per line)
3. Select profile to apply to all
4. Click "Add All"

### Supported Sites

Make-It-Offline supports 1000+ websites through yt-dlp, including:
- YouTube (videos, playlists, channels)
- Vimeo
- Dailymotion
- Facebook
- Instagram
- Twitter/X
- TikTok
- Twitch
- And many more!

For a complete list, run: `yt-dlp --list-extractors`

### Download Options

When adding a download, you can configure:

- **Quality Profile**: Choose from presets or custom
- **Output Folder**: Override default location
- **Filename Template**: Custom naming pattern
- **Subtitles**: Download closed captions
- **Thumbnail**: Save video thumbnail
- **Description**: Save video description
- **Comments**: Download video comments (YouTube)
- **Priority**: High, Normal, or Low

### Monitoring Downloads

The main window shows real-time download progress:

- **Progress Bar**: Visual completion percentage
- **Speed**: Current download speed
- **ETA**: Estimated time remaining
- **Status Icons**:
  - 🔄 Downloading
  - ⏸️ Paused
  - ✅ Completed
  - ❌ Failed
  - 🕐 Queued

---

## Managing Your Queue

### Queue Features

The download queue is persistent - it survives app restarts and system reboots!

#### Queue Actions
- **Pause/Resume**: Right-click → Pause/Resume (or press Space)
- **Cancel**: Right-click → Cancel (or press Delete)
- **Retry Failed**: Right-click → Retry
- **Clear Completed**: Queue menu → Clear Completed
- **Clear All**: Queue menu → Clear All

#### Prioritization
Change download priority to control order:

1. **Right-click** on a download
2. Select **"Set Priority"**
3. Choose:
   - **High**: Downloads first
   - **Normal**: Standard priority
   - **Low**: Downloads last

#### Reordering
Manually reorder queue items:

- **Drag & Drop**: Click and drag items to new position
- **Move to Top**: Right-click → Move to Top
- **Move Up/Down**: Right-click → Move Up/Down
- **Move to Bottom**: Right-click → Move to Bottom

#### Concurrent Downloads
Control how many videos download simultaneously:

1. Go to Settings → Downloads
2. Set "Max Concurrent Downloads" (1-10)
3. Recommended: 3-5 for optimal performance

### Queue Persistence

Your download queue is automatically saved and includes:
- Download URLs and settings
- Progress information
- Priority settings
- Retry count
- Error messages

If the app crashes or your system restarts, simply relaunch Make-It-Offline and your queue will resume!

---

## Download Profiles

Download profiles let you save quality presets for quick access.

### Built-in Profiles

| Profile | Video Quality | Audio Quality | Format | Use Case |
|---------|--------------|---------------|---------|----------|
| **Best Quality** | Best available | Best available | MP4 | Archival, maximum quality |
| **1080p HD** | 1920×1080 | 192 kbps | MP4 | Full HD videos |
| **720p HD** | 1280×720 | 128 kbps | MP4 | Good balance of quality/size |
| **480p SD** | 854×480 | 128 kbps | MP4 | Smaller files, mobile |
| **Audio Only** | None | Best available | MP3 | Music, podcasts |
| **Thumbnail** | Best + thumbnail | Best | MP4 | Videos with cover art |

### Creating Custom Profiles

1. Go to Settings → Download Profiles
2. Click "New Profile"
3. Configure settings:
   - **Name**: Profile name
   - **Video Quality**: Resolution or "best"
   - **Audio Quality**: Bitrate or "best"
   - **Format**: MP4, MKV, WEBM, etc.
   - **Embed Options**: Subtitles, thumbnail, metadata
4. Click "Save Profile"

### Advanced Profile Options

- **Custom yt-dlp Arguments**: Add any yt-dlp command-line options
- **Output Template**: Custom filename pattern (e.g., `%(title)s-%(id)s.%(ext)s`)
- **Post-Processing**: Convert formats, extract audio, etc.

### Applying Profiles

- **Default Profile**: Automatically applied to new downloads
- **Per-Download**: Select profile when adding download
- **Bulk Apply**: Select multiple downloads → Right-click → Apply Profile
- **Subscription Profile**: Set profile for channel/playlist subscriptions

---

## Search & Library

### Library View

The Library view shows all your downloaded videos with:
- Thumbnail preview
- Video title and duration
- Channel/uploader name
- Download date
- File size
- Video quality

### Refreshing Metadata

Titles, view counts, descriptions and thumbnails change after a download, and imported Tartube videos often lack a thumbnail or info file. **Refresh metadata** fetches them again without downloading the video:
- **One video**: right-click it in the Library → **Refresh metadata**.
- **Several videos**: click **Select**, tick them, then **Refresh metadata** in the selection toolbar.
- **A whole channel**: the **Refresh metadata of all videos** button on its row in Subscriptions asks first and says how many videos that is.

For a downloaded video the info file, thumbnail (and description, when Settings saves it) are written again next to the video, under the video's own name, replacing the old ones. The video file is never renamed, moved or downloaded again, even when the title changed. A video that was never downloaded only gets its library details updated. Each run is one operation in Queue → Operations ("Refreshed 48, 2 no longer available"). A video that is gone from the site keeps its file and gets the note "No longer available on the site (checked …)".

### Quick Search

The search bar provides instant results as you type:

1. Click search box (or press `Ctrl+F`)
2. Start typing - results update instantly
3. Results show with highlighted matches

### Advanced Search

Click the filter icon for advanced options:

#### Search Operators
- **Exact phrase**: Use quotes - `"exact phrase"`
- **AND operator**: Space between words - `word1 word2`
- **OR operator**: Use OR - `word1 OR word2`
- **NOT operator**: Use minus - `word1 -word2`
- **Wildcard**: Use asterisk - `travel*`

#### Filters
- **Date Range**: Videos from specific period
- **Duration**: Short (<4min), Medium (4-20min), Long (>20min)
- **Quality**: 4K, 1080p, 720p, etc.
- **File Size**: Small, medium, large
- **Status**: Downloaded, queued, failed
- **Channel**: Filter by specific channel
- **Has Subtitles**: Videos with captions
- **Format**: MP4, MKV, WEBM, etc.

### Search History & Saved Searches

#### Recent Searches
- Automatically saved
- Access via dropdown arrow in search box
- Clear history: Search menu → Clear History

#### Saved Searches
1. Perform a search
2. Click star icon to save
3. Name your search
4. Access from Search menu → Saved Searches

### Sorting Options

Sort your library by:
- **Date Added** (newest/oldest first)
- **Title** (A-Z/Z-A)
- **Duration** (longest/shortest)
- **File Size** (largest/smallest)
- **View Count** (most/least viewed)
- **Upload Date** (newest/oldest)

---

## Subscriptions

Subscribe to channels and playlists to automatically check for new content.

### Adding Subscriptions

#### Subscribe to Channel
1. Click "Subscriptions" in sidebar
2. Click "Add Channel"
3. Paste channel URL
4. Configure:
   - **Auto-Download**: Automatically download new videos
   - **Quality Profile**: Profile to use for downloads
   - **Check Interval**: How often to check for new content
5. Click "Subscribe"

#### Subscribe to Playlist
1. Click "Add Playlist"
2. Paste playlist URL
3. Configure settings (same as channel)
4. Click "Subscribe"

#### Add Several at Once
Paste several channel or playlist URLs into **+ Add**, one per line, and click **Add Subscription**. The dialog then shows what happened, e.g. "12 added, 2 merged into existing channels, 1 already subscribed, 1 not a valid URL", with a line per URL under **What happened to each URL** and **Copy result** / **Copy log** / **Open log folder**. One URL works as before.

A channel you already have is never added twice: when a URL is another address of a channel in your library (same channel ID, or one of its URLs), it is added to that channel's URLs instead. A channel you had unsubscribed from is subscribed again, with its folder, VPN route and URLs kept. New channels get their folder at their first download, like any channel added with **+ Add**; their names and pictures are fetched in the background, two at a time, as one operation in the Queue.

### Moving from YouTube

To bring your YouTube subscriptions over:

1. Go to [Google Takeout](https://takeout.google.com/), click **Deselect all**, then tick only **YouTube and YouTube Music**.
2. Under **All YouTube data included**, keep only **subscriptions**, then create the export and download it.
3. Unzip it. The file is `Takeout/YouTube and YouTube Music/subscriptions/subscriptions.csv` (the folder names are in your account's language).
4. In Make-It-Offline, open **Subscriptions → Import…**, click **Choose file…** and pick `subscriptions.csv`.

The preview lists every channel with what importing it will do: **New**, **Will merge into ‹name›** (a channel you already have under another URL), **Already subscribed** (cannot be ticked) or **Not readable (line N)**. Untick the ones you don't want, choose **Auto-download new videos** and a **VPN route** if you like, and click **Import**. The import is listed in the Queue's operations. Tick **Check imported channels now** to check each new channel right away, one after another, each with its own **Download All**; for hundreds of channels this takes a while, so it is off by default.

**Import…** also reads OPML files exported by other feed readers or apps (YouTube channel and playlist feeds), and text files with one URL per line (lines starting with `#` are skipped).

### Livestreams

A channel check tells livestreams apart from ordinary videos. In the check's output they are marked `UPCOMING (starts 18:00)`, `LIVE` or `WAS LIVE`, and in the Library and the video info they get a badge: **Upcoming · starts Tue 18:00**, **● Live** or **Was live**. **Show → Livestreams** in the Library lists the upcoming and live ones.

- **Not downloaded by mistake**: auto-download and a check's **Download All** leave out upcoming and live streams (the operation says how many are waiting). **Add to queue** on one, in the Library or with its URL in **Add URL**, asks whether to **Record** it instead or **Queue anyway**. Finished streams ("Was live") download like any video.
- **Watched**: Settings → Subscriptions → Livestreams watches upcoming and live streams (every 5 minutes by default) and tells you when one goes live ("‹Channel› is live: ‹Title›", with **Open in browser** and **Record**) and when it ends. A stream that hasn't started 24 hours after its scheduled time is no longer watched. Only a check that found a change shows up in Queue → Operations.
- **Recorded**: **Record livestream** in a video's menu records a live stream, or waits for an upcoming one and records it when it starts. Streams of channels with auto-download on are recorded on their own when they start (Settings → Subscriptions → Livestreams → **Record automatically when a stream starts**). A recording shows **● Recording 00:42:10 · 1.2 GB** in the Downloads list. **Stop recording** ends it and keeps what was recorded as a playable `.ts` file; **Cancel** throws it away. Recordings go into the channel's folder and run beside downloads, up to **Max simultaneous recordings** (2) at once. **Record from the beginning** (`--live-from-start`) works on some sites only (e.g. YouTube) and can use a lot of disk space. If yt-dlp says "no such option", press **Update yt-dlp** in Settings → Tools & updates.
- **After the stream**: **When a stream ends** decides whether the finished video is downloaded: for channels with auto-download on (the default), always, never, or only when the recording was interrupted. A complete recording is the video and nothing more is downloaded. When the finished video is downloaded beside a recording, the recording is kept as `Title (live recording).ts` next to it. A stream the site is still processing is waited for, up to 12 hours.

**Tip — check a channel's `/streams` tab:** a channel's normal address lists its uploads; streams are often on a separate tab. Click **Edit channel URLs** on the channel and add its streams address (e.g. `https://www.youtube.com/@channel/streams`) as an extra line, so checks look there too.

### Managing Subscriptions

#### View Subscriptions
The Subscriptions view shows:
- Channel/playlist thumbnail
- Name and subscriber count
- Last checked time
- Number of new videos
- Auto-download status

#### Check for New Videos
- **Manual Check**: Click refresh icon on subscription
- **Check All**: Click "Check All" button
- **Automatic**: Configured in settings (hourly, daily, etc.)

#### Subscription Settings
Right-click on subscription for options:
- **Enable/Disable Auto-Download**
- **Change Quality Profile**
- **Set Check Interval**
- **View Channel/Playlist** (opens in browser)
- **Unsubscribe**

### Schedules

**Subscriptions → Schedules** lists your schedules: what each one checks, when it runs (in your computer's local time), its next and last run, and what its last run did.

- **+ Add schedule** opens a form above the list. Give it a name, choose a **channel to check** (or enter a URL to download instead), a **repeat** (Once, Daily, Weekly, Monthly), a date and a time. Under **Advanced** you can use a cron expression (`minute hour day month weekday`, e.g. `0 2 * * 1-5`) instead.
- The clock button on a channel's row (**Schedule checks of …**) opens the same form with that channel chosen.
- If something is missing or wrong, the form says what under its fields: no channel or URL, a time that has passed for a one-time schedule, or a cron expression it cannot read.
- Each schedule has a switch to turn it on or off, **Run now**, **Edit** and **Delete** (which asks first). **Run now** keeps the schedule's next time as it is; its result can be copied, and the log copied or opened, from the panel it shows.

When a channel's schedule runs, it **checks the channel** the same way the check button does: the check is its own operation in **Queue → Operations**, it reads every address of the channel and skips videos already in the library, and the new videos it finds are queued one by one on the channel's VPN route. A URL schedule queues the URL.

- A schedule that was due while the app was closed runs **once** when the app starts, then waits for its next time. It does not run once for every missed day.
- A schedule does not start while yt-dlp is being updated; it runs a minute later.
- If its channel was removed, the schedule switches itself off and says "Channel no longer exists".

### Download Rules

**Subscriptions → Rules** lists rules that judge the videos a channel or playlist check finds (manual, scheduled or background checks):

- **Effect**: *Skip* (the video is not offered for download; the operation says "Skipped by rule …") or *Download* (queued automatically on the channel's VPN route, even when the channel does not auto-download).
- **Conditions**: title contains, uploader, duration, upload date range, uploaded in the last N days, views, has subtitles, and only for chosen channels and playlists. Regular expressions and resolution are under **Advanced**. Match **All** or **Any** of them.
- Rules run highest priority first (move them up and down); the first rule that matches wins. A condition whose data a check does not have (often upload date or views) does not match, and the operation says so.
- **Test** runs a rule against the library without changing anything.

### Stop Limits

- **Settings → Subscription Check**: stop checking a channel after N videos already in the library in a row (0 = check all). Playlists are always checked in full.
- **Settings → Download Behavior**: stop each batch (Download All, a schedule run, a rule's downloads) after N videos, N MB/GB or N minutes. Running downloads finish; the rest stay on the operation for Download All. A schedule can set its own limits under **Advanced → Limits**.

### Subscription Groups

Organize subscriptions into groups:

1. Click "New Group"
2. Name the group (e.g., "Tech Channels", "Music")
3. Drag subscriptions into group
4. Apply group settings to all members

---

## Settings & Configuration

### General Settings

- **Download Folder**: Default save location
- **Create Subfolders**: Organize by channel/date/playlist
- **File Naming**: Template for filenames
- **Language**: Application language
- **Theme**: Light/Dark/Auto
- **Start with Windows**: Launch on system startup
- **Minimize to Tray**: Keep running in system tray

### Download Settings

- **Max Concurrent Downloads**: 1-10 simultaneous downloads
- **Retry Failed Downloads**: Number of retry attempts
- **Speed Limit**: Bandwidth throttling (KB/s)
- **Prefer Free Formats**: Use open formats when available
- **Write Metadata**: Embed video information
- **Keep Partial Files**: Save incomplete downloads
- **SponsorBlock**: Off (default), **Mark segments as chapters** (chapters you can skip) or **Remove segments** (cut out of the video), for the ticked categories: Sponsor, Self-promotion, Interaction reminder (ticked by default), Intro, Outro, Preview, Off-topic music, Filler. Removing re-encodes around the cuts, which takes long for big files and shortens the video. Both need FFmpeg; without it, videos download without SponsorBlock and the app says so once. **Advanced: SponsorBlock server** sets another SponsorBlock server. A download profile whose custom arguments have their own `--sponsorblock-…` options uses those instead. If a download fails with "no such option", press **Update yt-dlp** in Settings → Tools & updates.

### Storage

**Settings → Library & storage → Storage** shows the free space of every drive the library uses (the download folder and every channel and playlist folder). A drive that is not connected shows as "Not available". **Analyze** counts the downloaded videos and shows the largest ones and the size per channel.

- **Pause downloads when free space is below N GB** (default 2, 0 = off): a download whose drive is below the limit does not start, the queue pauses and a notice names the drive. Free up space (or lower the limit) and press **Resume all**. The status bar shows the download drive's free space when it is under twice the limit.
- **Auto-delete old downloads** (off by default) is the master switch. It deletes old downloaded video files only of the channels, playlists and library folders where you turned auto-delete on; while the master switch is off nothing is deleted anywhere.
  - **Turning it on asks first.** A dialog says in plain words what will happen (files older than N days are permanently deleted from disk every day, only watched ones if ticked, favourites kept if ticked, archived videos never) and how many files and how much space would go right now, per item. **Turn on auto-delete** turns it on; **Cancel** leaves it off and saves nothing. Resetting the page turns it off, and importing an export file or upgrading never turns it on.
  - The switch also holds the defaults: **Older than N days**, **Only if watched** and **Keep favourites**.
  - **Per item**: right-click a library folder, or open the menu of a channel in the Library sidebar, or press the **Auto-delete** button of a channel or playlist row in Subscriptions, and choose **Auto-delete…**. Turn on **Auto-delete old videos of this …** and, if you like, give it its own **Older than** days (empty uses the default). Turning it on asks first, with what this item would lose now; **Cancel** leaves it off. If the master switch is off, the dialog says so and **Open Settings** takes you there. Items with auto-delete on show "auto-delete" (Library) or "Auto-delete on" (Subscriptions).
  - A video counts when its channel, its playlist or a library folder holding it (directly, or through a channel or playlist in that folder) has auto-delete on. When several do, **the longest "older than" wins**, so a video is kept as long as any of them wants it.
  - **Archived videos are never deleted** (Library → right-click → Archive (keep)), nor favourites while **Keep favourites** is ticked, nor files another video also uses, nor videos on a drive that is not connected.
  - The video file and its thumbnail, info file and subtitles are deleted; the video stays in the library as **Removed (auto-delete)**, so checks do not download it again, and **Download again** in its menu brings it back. Files are deleted, not moved to the recycle bin.
  - **Preview** lists what would go, per item; **Delete now** (only while the master switch is on) asks first. When on, it runs 5 minutes after start and then once a day, as an operation in **Queue → Operations**, with a system notification when it deleted something (General → Notifications → *Low disk space or auto-delete*).
  - Export files keep each item's auto-delete. Importing one turns it on for items only while the master switch is off; while it is on, those items stay off and the import says so. A Tartube import never turns auto-delete on.

### Network Settings

- **Proxy**: HTTP/SOCKS proxy configuration
- **Authentication**: Username/password for sites
- **Cookies**: Import browser cookies
- **User Agent**: Custom user agent string
- **Rate Limiting**: Delay between requests

### Advanced Settings

- **yt-dlp Path**: Location of yt-dlp executable
- **FFmpeg Path**: Location of FFmpeg (for conversions)
- **Database Location**: Where to store app database
- **Log Level**: Debug, Info, Warning, Error
- **Cache Size**: Thumbnail and metadata cache
- **Update Check**: Automatic update notifications

### Import/Export Settings

- **Export Data** (Settings → Data Management): writes the library to one JSON file: videos, channels with
  their download folders and extra addresses, playlists with their folders, library folders, tags, collections,
  download rules and schedules. Site logins are never exported.
- **Import Data…**: opens an export file (also one made by older versions), shows what is in it, and asks what to
  do with what is already in the library: *Skip existing*, *Update existing* or *Replace*. The library is backed up
  first. Channels are matched by any of their addresses, and a channel's folder is never blanked.
- **Reset**: Restore default settings
- **Backup**: Automatic database backups (Settings → Backups)

### Site Logins

Settings → **Site logins** keeps a username and password, or a cookies file, for sites that need a login. Paste a
video's address or type the site; the domain is saved. Passwords are kept in the system's secret store (Windows
DPAPI, macOS Keychain, the Secret Service on Linux) and are never shown again; if no secret store is available, a
key file is used and the section says so. Downloads pass the login to yt-dlp through a temporary config file that
is deleted when the download ends, so the password is never on a command line or in the log.

When a download fails because the site needs a login, its row and the error message offer **Add login**, which
opens the form with the site filled in. Retry the download after saving it.

### Window, Tray and Notifications

- **Show tray icon** (on by default): an icon with a menu: Show/Hide window, Add download…, Pause all, Resume all,
  Check all subscriptions, Open downloads folder, Quit.
- **Minimise to tray** and **Close to tray** (off by default) keep the app running with the window hidden. Quit
  from the tray icon's menu. On Linux without a tray (GNOME needs the AppIndicator extension) the window is never
  hidden.
- **Notifications**: system notifications for a finished download, a failed download, new videos found by a check
  (one summary per check) and a failed backup, each with its own switch. By default they appear only while the
  window is hidden or not focused. Clicking one shows the window on the matching screen.

Error and warning messages carry **Copy**, **Copy log** and **Open log folder** buttons.

### Duplicates

- Adding a video that is already in the library or the queue (any form of its address) shows a warning naming it,
  its channel and its file, with **Download anyway**, **Skip** and **Open folder**.
- Library → **Find duplicates** lists videos that are in the library more than once (same video ID, or optionally
  the same file contents). **Remove from library** removes one; tick **Also delete files** to also delete its file,
  thumbnail, subtitles and info file, after a confirmation.

---

## Keyboard Shortcuts

### Global Shortcuts

| Shortcut | Action |
|----------|--------|
| `Ctrl+N` | Add new download |
| `Ctrl+V` | Paste URL and download |
| `Ctrl+Shift+V` | Paste multiple URLs |
| `Ctrl+F` | Focus search box |
| `Ctrl+Q` | Quit application |
| `Ctrl+,` | Open settings |
| `F1` | Show help |
| `F5` | Refresh current view |

### Queue Management

| Shortcut | Action |
|----------|--------|
| `Space` | Pause/Resume selected |
| `Delete` | Cancel selected |
| `Ctrl+A` | Select all |
| `Ctrl+Shift+A` | Deselect all |
| `Ctrl+R` | Retry failed |
| `Ctrl+Up` | Move up |
| `Ctrl+Down` | Move down |
| `Ctrl+Home` | Move to top |
| `Ctrl+End` | Move to bottom |

### Navigation

| Shortcut | Action |
|----------|--------|
| `Alt+1` | Go to Downloads |
| `Alt+2` | Go to Queue |
| `Alt+3` | Go to Library |
| `Alt+4` | Go to Subscriptions |
| `Alt+5` | Go to Search |
| `Ctrl+Tab` | Next tab |
| `Ctrl+Shift+Tab` | Previous tab |

---

## Tips & Tricks

### Performance Tips

1. **Optimal Concurrent Downloads**: Use 3-5 concurrent downloads for best performance
2. **Quality vs Size**: 720p provides good balance of quality and file size
3. **Disable Thumbnails**: Turn off thumbnail embedding to save space
4. **Use Profiles**: Create profiles for different use cases
5. **Schedule Downloads**: Use auto-download during off-peak hours

### Organization Tips

1. **Use Subfolders**: Enable channel-based subfolders for organization
2. **Custom Templates**: Use `%(channel)s/%(upload_date)s-%(title)s.%(ext)s`
3. **Tag Videos**: Use the tagging system to categorize content
4. **Create Playlists**: Organize downloaded videos into custom playlists
5. **Regular Cleanup**: Use "Remove Completed" to clean queue

### Advanced Features

1. **Browser Integration**: Install browser extension for one-click downloads
2. **Command Line**: Use CLI mode for scripting and automation
3. **Watch Folder**: Set up folder monitoring for automatic imports
4. **Remote Access**: Enable web interface for remote management
5. **Backup Database**: Regularly backup your video database

### Troubleshooting Common Issues

#### "yt-dlp not found"
- Ensure yt-dlp is installed: `pip install --upgrade yt-dlp`
- Check path in Settings → Download Engine
- Try using full path to executable

#### Downloads Failing
- Update yt-dlp: Settings → Tools & updates → **Update yt-dlp**
- Check internet connection
- Try different quality profile
- Check if site needs authentication

#### Slow Performance
- Reduce concurrent downloads
- Check available disk space
- Disable thumbnail embedding
- Close other bandwidth-heavy applications

#### Videos Not Playing
- Install appropriate codecs
- Try different format (MP4 usually most compatible)
- Check if file downloaded completely

---

## Troubleshooting

### Common Error Messages

| Error | Cause | Solution |
|-------|-------|----------|
| **"Video unavailable"** | Video removed or private | Check if video is still accessible in browser |
| **"403 Forbidden"** | Geographic restriction | Use VPN or proxy |
| **"No space left"** | Disk full | Free up space or change download location |
| **"Connection timeout"** | Network issue | Check internet connection, retry download |
| **"Format not available"** | Quality not available | Try lower quality setting |
| **"Age restricted"** | Needs login | Add YouTube cookies in settings |

### Getting Help

1. **Check Logs**: View → Logs (or `%APPDATA%/Make-It-Offline/logs`)
2. **Debug Mode**: Enable in Settings → Advanced → Log Level → Debug
3. **Community Forum**: [GitHub Discussions](https://github.com/meywd/Make-It-Offline/discussions)
4. **Report Bug**: [GitHub Issues](https://github.com/meywd/Make-It-Offline/issues)
5. **Documentation**: [Online Docs](https://github.com/meywd/Make-It-Offline/tree/main/docs)

### Resetting the Application

If you encounter persistent issues:

1. **Reset Settings**: Settings → Advanced → Reset to Defaults
2. **Clear Cache**: Settings → Advanced → Clear Cache
3. **Fresh Start**:
   - Close application
   - Delete `%APPDATA%/Make-It-Offline`
   - Restart application

### Reporting Issues

When reporting issues, please include:
- Application version (Help → About)
- Operating system
- Steps to reproduce
- Error messages
- Log files (if applicable)

---

## Appendix

### File Locations

#### Windows
- **Application**: `C:\Program Files\MakeItOffline\`
- **Settings**: `%APPDATA%\Make-It-Offline\`
- **Database**: `%APPDATA%\Make-It-Offline\database.db`
- **Logs**: `%APPDATA%\Make-It-Offline\logs\`

#### macOS
- **Application**: `/Applications/MakeItOffline.app`
- **Settings**: `~/Library/Application Support/Make-It-Offline/`
- **Database**: `~/Library/Application Support/Make-It-Offline/database.db`
- **Logs**: `~/Library/Logs/Make-It-Offline/`

#### Linux
- **Application**: `/opt/makeitoffline/` or user directory
- **Settings**: `~/.config/Make-It-Offline/`
- **Database**: `~/.local/share/Make-It-Offline/database.db`
- **Logs**: `~/.local/share/Make-It-Offline/logs/`

### Filename Templates

Common template variables:
- `%(title)s` - Video title
- `%(id)s` - Video ID
- `%(channel)s` - Channel name
- `%(uploader)s` - Uploader name
- `%(upload_date)s` - Upload date (YYYYMMDD)
- `%(duration)s` - Duration in seconds
- `%(resolution)s` - Video resolution
- `%(ext)s` - File extension

Example templates:
- Default: `%(title)s.%(ext)s`
- Organized: `%(channel)s/%(upload_date)s - %(title)s.%(ext)s`
- Unique: `%(title)s - %(id)s.%(ext)s`
- Minimal: `%(id)s.%(ext)s`

### Command Line Usage

Make-It-Offline supports command-line arguments:

```bash
# Add download from command line
MakeItOffline --add-url "https://youtube.com/watch?v=..."

# Add with specific profile
MakeItOffline --add-url "..." --profile "720p HD"

# Start minimized
MakeItOffline --minimized

# Check subscriptions
MakeItOffline --check-subscriptions

# Export queue
MakeItOffline --export-queue queue.json
```

---

*Last updated: October 2024 | Version 0.2.0-beta*

For more information, visit our [GitHub repository](https://github.com/meywd/Make-It-Offline).