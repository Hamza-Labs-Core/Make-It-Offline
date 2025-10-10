# Make-It-Offline UX Design Specification

## Overview
This document specifies the user interface and user experience design for Make-It-Offline, a modern video downloading and management application.

## Design Philosophy
- **Clean & Modern**: Minimal visual clutter, focus on content
- **Performance First**: Lightweight UI, fast interactions
- **Progressive Disclosure**: Hide complexity, reveal advanced features when needed
- **Dark Mode First**: Default to dark mode with light mode option

---

## Color Palette

### Dark Theme (Default)
- **Background Primary**: `#1E1E1E` - Main background
- **Background Secondary**: `#2D2D2D` - Panels, cards
- **Background Tertiary**: `#3A3A3A` - Hover states, elevated elements
- **Surface**: `#252525` - Sidebar, navigation
- **Border**: `#404040` - Dividers, borders
- **Text Primary**: `#E0E0E0` - Main text
- **Text Secondary**: `#A0A0A0` - Secondary text, labels
- **Text Tertiary**: `#707070` - Disabled, hints
- **Accent Primary**: `#007ACC` - Primary actions, links
- **Accent Secondary**: `#00A8E8` - Hover states
- **Success**: `#4CAF50` - Completed downloads
- **Warning**: `#FF9800` - Warnings, processing
- **Error**: `#F44336` - Errors, failed downloads
- **Info**: `#2196F3` - Information

### Light Theme
- **Background Primary**: `#FFFFFF`
- **Background Secondary**: `#F5F5F5`
- **Background Tertiary**: `#E0E0E0`
- **Surface**: `#FAFAFA`
- **Border**: `#D0D0D0`
- **Text Primary**: `#212121`
- **Text Secondary**: `#616161`
- **Text Tertiary**: `#9E9E9E`
- **Accent Primary**: `#0078D4`
- **Accent Secondary**: `#106EBE`

---

## Typography

### Font Family
- **Primary**: System fonts
  - Windows: Segoe UI
  - macOS: SF Pro
  - Linux: Ubuntu, Roboto
- **Monospace**: Consolas, SF Mono, Monaco (for URLs, technical info)

### Type Scale
- **H1**: 28px / 700 weight - Page titles
- **H2**: 24px / 600 weight - Section headers
- **H3**: 20px / 600 weight - Subsection headers
- **H4**: 16px / 600 weight - Card titles
- **Body**: 14px / 400 weight - Main content
- **Small**: 12px / 400 weight - Captions, metadata
- **Tiny**: 10px / 400 weight - Labels

---

## Main Application Window

### Layout Dimensions
- **Minimum Window Size**: 1024x600px
- **Default Window Size**: 1280x720px
- **Recommended**: 1920x1080px

### Structure (3-Column Layout)

```
┌─────────────────────────────────────────────────────────┐
│  Titlebar (40px height)                                 │
├──────┬────────────────────────────────────┬─────────────┤
│      │  Main Content Area                 │   Details   │
│      │                                    │   Panel     │
│ Side │  - Download Queue                  │             │
│ bar  │  - Library View                    │   300px     │
│      │  - Channel Management              │   (collap-  │
│ 240px│  - Settings                        │    sible)   │
│      │                                    │             │
│(coll-│                                    │             │
│apsi- │                                    │             │
│ble)  │                                    │             │
│      │                                    │             │
├──────┴────────────────────────────────────┴─────────────┤
│  Status Bar (32px height)                               │
└─────────────────────────────────────────────────────────┘
```

---

## 1. Titlebar (40px)

### Components (Left to Right)
1. **App Icon** (32x32px) - Make-It-Offline logo
2. **App Title** - "Make-It-Offline"
3. **Search Bar** (400px width, center-aligned)
   - Placeholder: "Search library, channels, or add URL..."
   - Icon: Magnifying glass
   - Shortcut hint: "Ctrl+K"
4. **Action Buttons** (Right-aligned)
   - "New Download" button (Primary accent)
   - Settings icon
   - Theme toggle (Sun/Moon icon)
5. **Window Controls** (Far right)
   - Minimize, Maximize, Close

---

## 2. Sidebar (240px, collapsible)

### Navigation Items
1. **Downloads** (Active by default)
   - Icon: Download arrow
   - Badge: Active download count

2. **Library**
   - Icon: Grid/Collection
   - Badge: Total items count

3. **Channels**
   - Icon: Multiple users
   - Badge: Subscription count

4. **Playlists**
   - Icon: List
   - Badge: Playlist count

5. **Scheduled**
   - Icon: Clock
   - Badge: Upcoming count

---

### Quick Filters (Collapsible Section)
- **Status Filters**
  - All
  - Downloading (with progress indicator)
  - Completed (green checkmark)
  - Failed (red X)
  - Queued (clock icon)

- **Type Filters**
  - Videos
  - Audio
  - Playlists
  - Channels

### Storage Info (Bottom of Sidebar)
- Storage usage bar
- "X GB used of Y GB"
- Settings link

---

## 3. Main Content Area

### Download Queue View

#### Top Bar (60px)
- **View Toggle** (Left)
  - List view (default)
  - Grid view
  - Compact view

- **Sort & Filter** (Left-center)
  - Sort dropdown: "Date added", "Name", "Size", "Status", "Progress"
  - Filter button: Opens filter panel

- **Bulk Actions** (Right)
  - Select all checkbox
  - Start all button
  - Pause all button
  - Clear completed button

#### Download Items (List View)

**Single Download Item** (Height: 80px)
```
┌─────────────────────────────────────────────────────────┐
│ [□] [Thumbnail] Title of the video                      │
│     80x45px     Channel Name • 145 MB • 1080p          │
│                 [Progress Bar: 45%] 12 MB/s             │
│                 [⏸] [⏹] [⚙] [...] (Action buttons)     │
└─────────────────────────────────────────────────────────┘
```

**Components:**
1. **Checkbox** - For bulk selection
2. **Thumbnail** - Video preview (80x45px, 16:9 ratio)
3. **Title** - Primary text (1-2 lines, truncated with ...)
4. **Metadata Row** - Channel • File size • Quality
5. **Progress Bar** - Visual progress indicator
   - Colors:
     - Downloading: Blue `#007ACC`
     - Completed: Green `#4CAF50`
     - Failed: Red `#F44336`
     - Paused: Orange `#FF9800`
6. **Speed Indicator** - Download speed (right side)
7. **Action Buttons**
   - Pause/Resume
   - Stop
   - Settings (quality, format options)
   - More options (delete, retry, open folder)

#### Download Items (Grid View)

**Card Layout** (220x280px)
```
┌─────────────────┐
│                 │
│   Thumbnail     │
│   (200x112px)   │
│                 │
├─────────────────┤
│ Video Title     │
│ (2 lines max)   │
│                 │
│ Channel Name    │
│ 145 MB • 1080p  │
│                 │
│ [Progress: 45%] │
│ [▶] [⏹] [...]  │
└─────────────────┘
```

---

### Library View

#### Top Bar (60px)
- **View Options**
  - Grid size slider (Small → Medium → Large)
  - Sort: "Date added", "Name", "Duration", "Size"
  - Group by: "None", "Channel", "Playlist", "Date", "Quality"

- **Actions** (Right)
  - Import/Export
  - Tag manager
  - Bulk edit

#### Content Grid

**Video Card** (Medium size: 280x320px)
```
┌─────────────────────────┐
│                         │
│     Thumbnail           │
│     (280x157px)         │
│     [Duration]          │
│                         │
├─────────────────────────┤
│ [✓] Video Title         │
│     (2 lines max)       │
│                         │
│ Channel Name            │
│ 2 days ago • 1.2K views │
│                         │
│ [▶ Play] [+ Queue] [...] │
└─────────────────────────┘
```

**Features:**
- **Hover Actions**
  - Play button overlay
  - Quick actions menu
  - Tag editor

- **Context Menu** (Right-click)
  - Play
  - Add to queue
  - Re-download
  - Properties
  - Delete
  - Open location

- **Tags** - Color-coded labels
- **Watch Status** - Progress bar at bottom
- **Quality Badge** - 4K, 1080p, 720p indicator

---

### Channel Management View

#### Channel Card (List Item: Full width, 100px height)
```
┌─────────────────────────────────────────────────────────┐
│ [Avatar]  Channel Name                    [Subscribe ▼] │
│  80x80    @handle • 150 videos • Last: 2 hours ago      │
│           Auto-download: ON • Quality: 1080p            │
│           [Open] [Settings] [Refresh] [Unsubscribe]     │
└─────────────────────────────────────────────────────────┘
```

**Components:**
1. **Channel Avatar** - 80x80px
2. **Channel Info**
   - Name (H4 typography)
   - Handle
   - Video count
   - Last upload time
3. **Subscription Settings**
   - Auto-download toggle
   - Quality preference
   - Download location
4. **Action Buttons**
   - Open channel page
   - Settings
   - Refresh/Check for new
   - Unsubscribe

#### Settings Panel (Expandable)
- Auto-download new videos: Toggle
- Quality preference: Dropdown
- Download location: Path selector
- File naming pattern: Text input
- Notification settings: Checkboxes

---

## 4. Details Panel (300px, collapsible)

### Download Details (When download selected)
```
┌─────────────────────────┐
│ Thumbnail (280x157)     │
│                         │
├─────────────────────────┤
│ Video Title             │
│                         │
│ Channel Name            │
│ Duration: 12:34         │
│                         │
│ ─── Status ───          │
│ Downloading             │
│ 145 MB / 320 MB         │
│ Speed: 12 MB/s          │
│ ETA: 15 seconds         │
│                         │
│ ─── Settings ───        │
│ Quality: 1080p          │
│ Format: MP4             │
│ Audio: AAC 256kbps      │
│ Subtitles: EN           │
│                         │
│ ─── Location ───        │
│ /Videos/Downloads/      │
│ [Open Folder]           │
│                         │
│ ─── Actions ───         │
│ [Pause Download]        │
│ [Cancel Download]       │
│ [Advanced Settings]     │
└─────────────────────────┘
```

### Video Details (When library item selected)
```
┌─────────────────────────┐
│ Thumbnail               │
│ [▶ Play]                │
│                         │
├─────────────────────────┤
│ Video Title             │
│ Channel Name            │
│                         │
│ ─── Info ───            │
│ Duration: 12:34         │
│ Views: 1.2M             │
│ Published: 2 days ago   │
│ Downloaded: Today       │
│                         │
│ ─── Description ───     │
│ (Scrollable text)       │
│                         │
│ ─── Tags ───            │
│ [Tutorial] [Code]       │
│ [+ Add tag]             │
│                         │
│ ─── File Info ───       │
│ Size: 145 MB            │
│ Quality: 1080p          │
│ Format: MP4             │
│                         │
│ ─── Actions ───         │
│ [Re-download]           │
│ [Convert Format]        │
│ [Edit Metadata]         │
│ [Delete]                │
└─────────────────────────┘
```

---

## 5. Status Bar (32px)

### Components (Left to Right)
1. **Network Status** (Left)
   - Icon: Network/offline indicator
   - Text: "Online" or "Offline"

2. **Active Downloads** (Left-center)
   - Icon: Download arrow
   - Text: "3 downloading, 5 queued"
   - Mini progress indicator

3. **Storage** (Center-right)
   - Icon: Hard drive
   - Text: "145 GB / 500 GB used"
   - Mini bar indicator

4. **Speed Meter** (Right)
   - Icon: Speedometer
   - Text: "↓ 12.5 MB/s"

5. **Notifications** (Far right)
   - Bell icon with badge
   - Click to open notification panel

---

## 6. Modals & Dialogs

### Add Download Dialog (600x400px)
```
┌─────────────────────────────────┐
│ New Download                  [X]│
├─────────────────────────────────┤
│                                 │
│ URL or Search:                  │
│ [____________________________]  │
│ [Paste] [Fetch Info]            │
│                                 │
│ ─── Preview ───                 │
│ [Thumbnail] Title               │
│             Channel • Duration  │
│                                 │
│ ─── Options ───                 │
│ Quality:    [1080p ▼]          │
│ Format:     [MP4 ▼]            │
│ Audio:      [AAC 256kbps ▼]    │
│ Subtitles:  [English ▼]        │
│ Location:   [/Videos/... ▼]    │
│                                 │
│ [☐] Start immediately           │
│ [☐] Add to queue               │
│                                 │
│         [Cancel] [Download]     │
└─────────────────────────────────┘
```

### Settings Dialog (800x600px, Tabbed)

**Tabs:**
1. General
2. Downloads
3. Library
4. Network
5. Advanced

**General Tab:**
- Theme: Dark / Light / Auto
- Language: Dropdown
- Startup: Open on boot checkbox
- Updates: Auto-check updates

**Downloads Tab:**
- Default quality
- Default format
- Concurrent downloads slider (1-10)
- Download location
- File naming pattern
- Automatic organization rules

**Network Tab:**
- Bandwidth limit
- Proxy settings
- Connection timeout
- Retry attempts

---

## 7. Interactive States

### Buttons
- **Default**: Border, subtle shadow
- **Hover**: Slightly brighter background
- **Active/Pressed**: Darker, inset shadow
- **Disabled**: 40% opacity, no pointer

### Cards/Items
- **Default**: Flat, border
- **Hover**: Elevated shadow, border highlight
- **Selected**: Accent color border, subtle background
- **Focus**: Outline ring (accessibility)

### Progress Bars
- **Background**: `#3A3A3A` (dark) / `#E0E0E0` (light)
- **Fill**: Gradient based on status
- **Height**: 4px (default), 8px (prominent)
- **Animation**: Smooth fill transition, pulsing for active downloads

---

## 8. Spacing System

**Base Unit**: 4px

- **XXS**: 4px - Tight spacing, icon padding
- **XS**: 8px - Card padding, small gaps
- **SM**: 12px - Default gaps between elements
- **MD**: 16px - Section spacing
- **LG**: 24px - Major section spacing
- **XL**: 32px - Page margins
- **XXL**: 48px - Hero spacing

---

## 9. Icons

### Icon Set
- **Style**: Outlined (Feather Icons or similar)
- **Size**: 16px (small), 20px (default), 24px (large)
- **Stroke**: 2px
- **Color**: Inherit from text color

### Common Icons
- Download: ⬇ (arrow down)
- Upload: ⬆ (arrow up)
- Play: ▶
- Pause: ⏸
- Stop: ⏹
- Settings: ⚙
- Search: 🔍
- More: ⋯ (three dots)
- Check: ✓
- Close: ✕
- Folder: 📁
- Video: 🎬
- Audio: 🎵

---

## 10. Animations & Transitions

### Duration
- **Instant**: 0ms - Immediate feedback
- **Fast**: 100ms - Hover states
- **Normal**: 200ms - Default transitions
- **Slow**: 300ms - Modal open/close
- **Slower**: 500ms - Page transitions

### Easing
- **Default**: `cubic-bezier(0.4, 0.0, 0.2, 1)` - Material Design standard
- **Enter**: `cubic-bezier(0.0, 0.0, 0.2, 1)` - Deceleration
- **Exit**: `cubic-bezier(0.4, 0.0, 1, 1)` - Acceleration

### Animation Examples
- **Fade In**: Opacity 0 → 1 (200ms)
- **Slide In**: Transform translateY(20px) → 0 (300ms)
- **Scale Pop**: Transform scale(0.9) → 1 (150ms)
- **Progress Bar**: Width animation with easing (500ms)

---

## 11. Responsive Behavior

### Breakpoints
- **Compact**: < 1024px - Collapse details panel, simplified layout
- **Standard**: 1024px - 1440px - Default 3-column layout
- **Wide**: > 1440px - Wider main content, larger cards

### Collapsible Elements
1. **Sidebar**
   - Collapsed: 60px (icons only)
   - Expanded: 240px (full labels)

2. **Details Panel**
   - Hidden: Main content full width
   - Visible: 300px panel on right

3. **Filters**
   - Mobile: Overlay modal
   - Desktop: Inline panel

---

## 12. Accessibility

### Keyboard Navigation
- **Tab**: Navigate between interactive elements
- **Enter/Space**: Activate buttons
- **Ctrl+K**: Open search
- **Ctrl+N**: New download
- **Ctrl+,**: Settings
- **Esc**: Close modals/dialogs
- **Arrow Keys**: Navigate lists/grids

### Focus Indicators
- **Ring**: 2px solid accent color
- **Offset**: 2px from element
- **High Contrast**: Ensure visible in all themes

### Screen Readers
- Proper ARIA labels on all interactive elements
- Status updates announced
- Progress changes reported
- Error messages clear and actionable

### Color Contrast
- **Text Primary**: Minimum 7:1 contrast ratio (AAA)
- **Text Secondary**: Minimum 4.5:1 contrast ratio (AA)
- **Interactive Elements**: Minimum 3:1 contrast ratio

---

## 13. Component Library (Reusable Elements)

### 1. Download Card Component
- Thumbnail
- Title
- Metadata
- Progress bar
- Action buttons

### 2. Video Card Component
- Thumbnail with duration
- Title
- Channel info
- Stats
- Actions

### 3. Channel Card Component
- Avatar
- Name & handle
- Stats
- Subscription controls

### 4. Progress Indicator Component
- Linear bar
- Circular spinner
- Percentage text

### 5. Button Component
- Primary (Filled)
- Secondary (Outlined)
- Ghost (Text only)
- Icon button

### 6. Input Component
- Text input
- Search input
- Dropdown/Select
- Checkbox
- Toggle switch
- Slider

---

## 14. Empty States

### No Downloads
```
┌─────────────────────────────────┐
│                                 │
│         [Download Icon]         │
│                                 │
│     No downloads yet            │
│                                 │
│  Click "New Download" or paste  │
│  a URL to get started           │
│                                 │
│      [+ New Download]           │
│                                 │
└─────────────────────────────────┘
```

### No Library Items
```
┌─────────────────────────────────┐
│                                 │
│         [Library Icon]          │
│                                 │
│     Your library is empty       │
│                                 │
│  Downloaded videos will appear  │
│  here                           │
│                                 │
└─────────────────────────────────┘
```

### No Search Results
```
┌─────────────────────────────────┐
│                                 │
│         [Search Icon]           │
│                                 │
│   No results for "query"        │
│                                 │
│  Try different keywords or      │
│  check your spelling            │
│                                 │
└─────────────────────────────────┘
```

---

## 15. Error States

### Download Failed
- Error icon (red)
- Clear error message
- Suggested actions:
  - Retry download
  - Check URL
  - Contact support
  - View logs

### Network Error
- Offline indicator
- Graceful degradation
- Queue for retry when online
- Manual retry option

### Storage Full
- Warning dialog
- Storage usage visualization
- Actions:
  - Clean up completed
  - Change location
  - Increase storage

---

## 16. Loading States

### Skeleton Screens
Use for:
- Initial page load
- Content fetch
- Search results

**Pattern:**
- Animated gradient shimmer
- Match layout structure
- Gray boxes for text
- Circles for avatars

### Spinners
Use for:
- Button loading state
- Inline actions
- Small operations

**Style:**
- Circular
- Accent color
- 20px default size

### Progress Bars
Use for:
- Downloads
- File operations
- Multi-step processes

---

## 17. Notification System

### Toast Notifications (Bottom-right, 400x80px)
```
┌─────────────────────────┐
│ [i] Download Complete   │
│     Video Title         │
│     [View] [Dismiss]    │
└─────────────────────────┘
```

**Types:**
1. **Info** - Blue icon
2. **Success** - Green checkmark
3. **Warning** - Orange exclamation
4. **Error** - Red X

**Behavior:**
- Auto-dismiss: 5 seconds (info/success), 10 seconds (warning/error)
- Manual dismiss: X button
- Stack: Max 3 visible
- Click: Navigate to related content

### Notification Center (Panel)
- All notifications history
- Filter by type
- Clear all option
- Mark as read

---

## 18. Dark Mode Specifics

### Elevation (Shadows)
- **Level 1**: `0 2px 4px rgba(0,0,0,0.3)`
- **Level 2**: `0 4px 8px rgba(0,0,0,0.4)`
- **Level 3**: `0 8px 16px rgba(0,0,0,0.5)`
- **Level 4**: `0 12px 24px rgba(0,0,0,0.6)`

### Surface Colors
Use lighter backgrounds for elevated elements:
- Base: `#1E1E1E`
- Elevated 1: `#252525`
- Elevated 2: `#2D2D2D`
- Elevated 3: `#3A3A3A`

---

## Implementation Priority

### Phase 1 (MVP)
1. ✅ Main window layout
2. ✅ Download queue (list view)
3. ✅ Basic library (grid view)
4. ✅ Add download dialog
5. ✅ Status bar

### Phase 2
6. Details panel
7. Channel management
8. Grid view for downloads
9. Settings dialog
10. Search functionality

### Phase 3
11. Advanced filters
12. Bulk operations
13. Tag system
14. Playlist management
15. Scheduled downloads

### Phase 4
16. Themes customization
17. Plugin system UI
18. Advanced export options
19. Statistics dashboard
20. Mobile companion UI

---

## Design Files

### Recommended Penpot Structure
```
Make-It-Offline/
├── 01-Design-System/
│   ├── Colors
│   ├── Typography
│   ├── Icons
│   └── Components
├── 02-Main-Window/
│   ├── Layout
│   ├── Titlebar
│   ├── Sidebar
│   └── Status-Bar
├── 03-Download-Queue/
│   ├── List-View
│   ├── Grid-View
│   └── Compact-View
├── 04-Library/
│   ├── Grid-Layout
│   └── Video-Cards
├── 05-Modals/
│   ├── Add-Download
│   ├── Settings
│   └── Confirmations
└── 06-States/
    ├── Empty-States
    ├── Error-States
    └── Loading-States
```

---

## Next Steps

1. **Create Penpot Project** - Set up the project structure
2. **Build Design System** - Colors, typography, components
3. **Design Main Screens** - Window layout, download queue, library
4. **Create Prototypes** - Interactive flows for key user journeys
5. **User Testing** - Validate design with target users
6. **Developer Handoff** - Export assets, specs, and guidelines

---

*Last Updated: 2025-10-09*
*Version: 1.0.0*
