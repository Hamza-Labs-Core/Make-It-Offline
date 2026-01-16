# Status Bar Design Specification

## Visual Design Reference

### Layout Dimensions

```
┌─────────────────────────────────────────────────────────────────┐
│ Main Content Area                                               │
│                                                                 │
├─────────────────────────────────────────────────────────────────┤
│ [▼] Ready                                    [⏸] [✕]           │  ← 32px (collapsed)
└─────────────────────────────────────────────────────────────────┘
```

**Expanded State (up to 300px):**
```
┌─────────────────────────────────────────────────────────────────┐
│ Main Content Area                                               │
│                                                                 │
├─────────────────────────────────────────────────────────────────┤
│ [▲] 3 jobs running    ████░░░░░░ 45%  [↓ 2] [⊕ 1]  [⏸] [✕]   │  ← 32px
├─────────────────────────────────────────────────────────────────┤
│ Background Jobs                              [Clear Completed] │  ← Header
├─────────────────────────────────────────────────────────────────┤
│ [🔵] Downloading video                            [i] [✕]      │
│      50% - 450 MB / 900 MB - 5.2 MB/s                          │
│      ████████████░░░░░░░░                                       │
├─────────────────────────────────────────────────────────────────┤
│ [🔵] Checking subscriptions                       [i] [✕]      │
│      Found 3 new videos                                         │
├─────────────────────────────────────────────────────────────────┤
│ [🟢] Importing from Tartube                       [i]          │
│      Complete - 250/250 items                                   │
└─────────────────────────────────────────────────────────────────┘
```

### Color Palette

**Background Colors:**
- Status Bar Background: `#1A1A1A`
- Expanded Panel Background: `#252525`
- Header Background: `#1E1E1E`
- Border Color: `#2D2D2D`

**Status Colors:**
- Running (Blue): `#0078D4`
- Complete (Green): `#107C10`
- Failed (Red): `#E81123`
- Paused (Orange): `#F7630C`
- Queued (Gray): `#909090`
- Cancelled (Gray): `#909090`

**Text Colors:**
- Primary Text: `#FFFFFF` (White)
- Secondary Text: `#909090` (Gray)
- Tertiary Text: `#707070` (Darker Gray)

### Typography

**Status Summary:**
- Font Size: 12px
- Font Weight: Regular
- Color: White (#FFFFFF)

**Job Titles:**
- Font Size: 12px
- Font Weight: SemiBold
- Color: White (#FFFFFF)

**Progress Text:**
- Font Size: 11px
- Font Weight: Regular
- Color: Gray (#909090)

**Item Counts:**
- Font Size: 10px
- Font Weight: Regular
- Color: Darker Gray (#707070)

**Badge Text:**
- Font Size: 10px
- Font Weight: Bold
- Color: White (#FFFFFF)

### Icon Specifications

**Icon Size:**
- Status Bar Icons: 14px × 14px
- Job Type Icons: 16px × 16px
- Action Buttons: 14px × 14px

**Icon Library:** Material Design Icons (Path Data)

**Job Type Icons:**
```
Download:      ↓ (download arrow)
Subscription:  ✓ (checkmark in circle)
AutoDownload:  ↻ (refresh arrows)
Import:        ↕ (up/down arrows)
Export:        ↑ (upload arrow)
Database:      ✓ (checkmark in circle)
Conversion:    ♪ (music note)
```

### Component Specifications

#### Collapsed Status Bar

**Height:** 32px
**Padding:** 12px horizontal, 0px vertical
**Border:** 1px top (#2D2D2D)

**Elements:**
1. Expand/Collapse Button (left)
2. Status Icon (spinning when active)
3. Status Text
4. Job Count Badge (blue pill)
5. Mini Progress Bar (200px wide, 4px height)
6. Progress Percentage (11px text)
7. Quick Stats (downloading/queued counts)
8. Action Buttons (Pause All, Cancel All)

#### Expanded Job List

**Max Height:** 300px (scrollable)
**Header Height:** 32px
**Job Item Height:** Variable (48-72px based on content)

**Job Item Layout:**
```
┌──────────────────────────────────────────────────────────────┐
│ [Icon]  Title                                    [i] [✕]     │
│ (32×32) Progress text                                        │
│         Items count                                          │
│         ████████████░░░░░░░░ (progress bar, 3px height)      │
└──────────────────────────────────────────────────────────────┘
```

**Grid Layout:**
- Column 0: Icon (32px + 12px margin)
- Column 1: Content (flex)
- Column 2: Actions (48px)

#### Progress Bars

**Mini Progress Bar (collapsed):**
- Width: 200px
- Height: 4px
- Border Radius: 2px
- Background: #2D2D2D
- Foreground: #0078D4

**Job Progress Bar (expanded):**
- Width: 100%
- Height: 3px
- Border Radius: 1.5px
- Background: #2D2D2D
- Foreground: Status Color

#### Badges

**Job Count Badge:**
- Background: #0078D4
- Padding: 6px horizontal, 2px vertical
- Border Radius: 10px
- Font Size: 10px
- Font Weight: Bold

**Status Indicators:**
- Width: 32px
- Height: 32px
- Border Radius: 6px
- Background: Status Color
- Icon: 16×16px white

### Interaction States

#### Hover States

**Status Bar (collapsed):**
- Cursor: Pointer
- No visual change (entire bar is clickable)

**Job Items:**
- Background: #2A2A2A (slightly lighter)
- Transition: 150ms ease

**Action Buttons:**
- Background: #2D2D2D
- Icon Color: White (#FFFFFF)
- Transition: 150ms ease

#### Pressed States

**Action Buttons:**
- Background: #3A3A3A
- Transition: 100ms ease

#### Disabled States

**Non-Cancellable Jobs:**
- Cancel button hidden
- Detail button remains visible

**No Active Jobs:**
- Pause All/Cancel All buttons hidden
- Status text: "Ready"
- No progress bar visible

### Animations

#### Expand/Collapse
- Duration: 250ms
- Easing: ease-in-out
- Property: Height (0 → 300px)

#### Active Job Icon
- Animation: Continuous rotation (2s per cycle)
- Easing: linear
- Only active when status = Running

#### Progress Bar
- Transition: Width (150ms ease-out)
- Update Rate: Max 10 updates per second

#### Job Completion
- Fade out: 300ms (after 3 second delay)
- Remove from list

### Accessibility

#### Keyboard Navigation
- Tab: Navigate between interactive elements
- Enter/Space: Activate buttons
- Escape: Collapse expanded panel

#### Screen Reader Support
- Expand button: "Expand to show background jobs"
- Job items: "Downloading video, 50% complete, 450 MB of 900 MB"
- Action buttons: "Cancel download" / "View details"

#### Color Contrast
- All text meets WCAG AA standards
- Status colors are supplemented with icons
- High contrast mode support

### Responsive Behavior

**Narrow Windows (< 800px):**
- Hide progress text
- Stack job stats vertically
- Reduce mini progress bar to 150px

**Very Narrow (< 600px):**
- Hide mini progress bar
- Show only status text and badge
- Reduce action button sizes

### Edge Cases

**Many Jobs (10+):**
- Scrollable list with 300px max height
- Grouped summary in collapsed state ("10 jobs running")

**Long Job Titles:**
- Truncate with ellipsis at 40 characters
- Full title in tooltip on hover

**Stalled Jobs:**
- Show "Stalled" status after 5 minutes of no progress
- Different icon/color to indicate issue

**Zero Byte Progress:**
- Show indeterminate progress bar (animated)
- Text: "Preparing..." instead of "0%"

### Implementation Notes

**XAML Structure:**
```xml
<Border> <!-- Status Bar Container -->
  <Grid RowDefinitions="32,Auto">
    <Border Grid.Row="0"> <!-- Collapsed Bar -->
      <Grid ColumnDefinitions="Auto,*,Auto,Auto">
        <!-- Status, Progress, Stats, Actions -->
      </Grid>
    </Border>

    <Border Grid.Row="1" IsVisible="{Binding IsExpanded}"> <!-- Expanded Panel -->
      <Grid RowDefinitions="Auto,*">
        <Border Grid.Row="0"> <!-- Header -->
        <ScrollViewer Grid.Row="1"> <!-- Job List -->
          <ItemsControl ItemsSource="{Binding ActiveJobs}">
            <!-- Job item template -->
          </ItemsControl>
        </ScrollViewer>
      </Grid>
    </Border>
  </Grid>
</Border>
```

**Performance Optimization:**
- Virtualize job list for 50+ items
- Throttle progress updates (max 10/sec)
- Only render expanded panel when visible
- Debounce status text updates

### Design Rationale

1. **Bottom Placement**: Non-intrusive, familiar from IDEs
2. **Collapsible**: Minimal space when not needed
3. **Color-Coded**: Quick visual status recognition
4. **Detailed on Demand**: Expand for full information
5. **Actionable**: Quick actions without navigation
6. **Consistent**: Follows app's dark theme design system
7. **Informative**: Shows progress, speed, item counts
8. **Accessible**: Keyboard and screen reader support

### Design Inspiration

- Visual Studio Code Status Bar
- JetBrains IDE Status Bar
- Discord Download Manager
- Chrome Download Shelf
- Windows 11 Notification Center
