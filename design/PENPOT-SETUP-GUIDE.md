# Penpot Setup Guide for Make-It-Offline

## Quick Start

Since the Penpot API encountered issues, this guide will help you manually create the designs in Penpot based on the specifications in `UX-DESIGN-SPEC.md`.

## Project Setup

### 1. Open Penpot
- Navigate to your local Penpot instance: http://localhost:9001
- Log in to your account

### 2. Create Project Structure
You already have:
- **Team**: meywd
- **Project**: Make-It-Offline (ID: `689fbaf0-efce-81fe-8006-ed10856816e8`)
- **File**: Main Window (ID: `689fbaf0-efce-81fe-8006-ed108f8a2104`)

### 3. Create Additional Files
In the Make-It-Offline project, create these files:
- `01-Design-System` - Color palette, typography, components
- `02-Download-Queue` - List and grid view designs
- `03-Library-View` - Video library interface
- `04-Channel-Management` - Channel subscription UI
- `05-Dialogs` - Modals and popups
- `06-Components` - Reusable UI components

---

## Design System Setup

### File: 01-Design-System

#### Create Color Palette

**Dark Theme Colors:**
1. Create rectangles (100x100px) for each color
2. Label each with the color name and hex code
3. Organize in a grid layout

```
Background Primary   #1E1E1E
Background Secondary #2D2D2D
Background Tertiary  #3A3A3A
Surface             #252525
Border              #404040
Text Primary        #E0E0E0
Text Secondary      #A0A0A0
Accent Primary      #007ACC
Success             #4CAF50
Warning             #FF9800
Error               #F44336
```

#### Create Typography Samples

Create text elements with these styles:
- **H1**: 28px / Bold - "Main Heading"
- **H2**: 24px / Semibold - "Section Heading"
- **H3**: 20px / Semibold - "Subsection Heading"
- **Body**: 14px / Regular - "Body text content"
- **Small**: 12px / Regular - "Caption text"

#### Create Component Library

Build these reusable components:

1. **Button Component**
   - Primary button (filled)
   - Secondary button (outlined)
   - Ghost button (text only)
   - Sizes: Small (32px), Medium (40px), Large (48px)

2. **Card Component**
   - Video card with thumbnail
   - Download item card
   - Channel card

3. **Input Component**
   - Text input
   - Search input with icon
   - Dropdown/Select

4. **Progress Bar**
   - Horizontal bar (different states: downloading, completed, failed)
   - Height: 4px

---

## Main Window Layout

### File: Main Window

#### Create Artboards

1. **Desktop Frame** (1280x720px)
   - Background: `#1E1E1E`
   - Name: "Main Window - Default View"

2. **Wide Desktop Frame** (1920x1080px)
   - Name: "Main Window - Wide View"

3. **Compact Frame** (1024x600px)
   - Name: "Main Window - Compact View"

#### Build Layout Structure

**Step-by-step:**

1. **Titlebar** (Full width x 40px)
   - Background: `#252525`
   - Border bottom: 1px `#404040`
   - Add:
     - App icon (32x32px)
     - App title "Make-It-Offline"
     - Search bar (400px width, centered)
     - Action buttons (right-aligned)

2. **Sidebar** (240px x remaining height)
   - Background: `#252525`
   - Border right: 1px `#404040`
   - Add navigation items:
     - Downloads (with icon)
     - Library
     - Channels
     - Playlists
     - Scheduled

3. **Main Content Area** (Fill remaining space)
   - Background: `#1E1E1E`
   - Top bar (60px height)
   - Content area (scrollable)

4. **Details Panel** (300px x remaining height)
   - Background: `#252525`
   - Border left: 1px `#404040`

5. **Status Bar** (Full width x 32px)
   - Background: `#252525`
   - Border top: 1px `#404040`

---

## Download Queue Design

### File: 02-Download-Queue

#### List View

1. Create frame: 1280x720px
2. Build download item (dimensions: 80px height):
   ```
   [Checkbox] [Thumbnail 80x45] [Title + Metadata] [Progress Bar] [Actions]
   ```
3. Create multiple states:
   - Downloading (blue progress)
   - Completed (green progress)
   - Failed (red progress)
   - Paused (orange progress)
   - Queued (gray)

#### Grid View

1. Create card component: 220x280px
2. Elements:
   - Thumbnail: 200x112px
   - Title: 2 lines max, 14px
   - Metadata: Channel, size, quality
   - Progress bar: Full width, 4px
   - Action buttons: Play, Stop, More

---

## Library View Design

### File: 03-Library-View

#### Video Grid

1. Create video card: 280x320px
2. Components:
   - Thumbnail: 280x157px (16:9 ratio)
   - Duration overlay: Bottom-right corner
   - Title: 2 lines, 14px
   - Channel name: 12px, `#A0A0A0`
   - Metadata: "2 days ago • 1.2K views"
   - Actions: Play, Queue, More

3. Create hover state:
   - Elevated shadow
   - Play button overlay
   - Quick actions visible

4. Create selected state:
   - Border: 2px `#007ACC`
   - Background: `#2D2D2D`

---

## Dialogs

### File: 05-Dialogs

#### Add Download Dialog (600x400px)

1. Create modal overlay (full screen, semi-transparent)
2. Dialog container:
   - Background: `#2D2D2D`
   - Border-radius: 8px
   - Shadow: Level 4
3. Content:
   - Title: "New Download"
   - URL input field
   - Preview section
   - Options section (quality, format, location)
   - Action buttons (Cancel, Download)

#### Settings Dialog (800x600px)

1. Create tabbed interface:
   - Tab bar at top
   - Content area below
2. Tabs:
   - General
   - Downloads
   - Library
   - Network
   - Advanced

---

## Component Creation Tips

### Using Penpot Effectively

1. **Use Components**
   - Create master components for reusable elements
   - Use instances across designs
   - Changes to master propagate to instances

2. **Use Flexbox**
   - Set containers to flex layout
   - Auto-spacing between elements
   - Responsive resizing

3. **Use Styles**
   - Create color styles for your palette
   - Create text styles for typography
   - Apply consistently across designs

4. **Use Grids**
   - Set up 8px or 4px grid
   - Enable snap to grid
   - Maintain consistent spacing

5. **Use Prototyping**
   - Link artboards for user flows
   - Add interactions (click, hover)
   - Preview the flow

---

## Recommended Workflow

### Day 1: Foundation
1. ✅ Set up color palette
2. ✅ Create typography styles
3. ✅ Build basic components (buttons, inputs, cards)

### Day 2: Main Layout
4. Design main window structure
5. Create titlebar
6. Design sidebar navigation
7. Build status bar

### Day 3: Download Queue
8. Design list view items
9. Create grid view cards
10. Design different states (downloading, completed, etc.)

### Day 4: Library
11. Design video card component
12. Create grid layout
13. Add hover and selected states

### Day 5: Dialogs & Details
14. Design add download dialog
15. Create settings dialog
16. Build details panel

### Day 6: Polish
17. Add interactions and prototyping
18. Create additional states
19. Design empty states
20. Add error states

---

## Keyboard Shortcuts (Penpot)

- **R**: Rectangle tool
- **T**: Text tool
- **O**: Circle tool
- **Ctrl+G**: Group selection
- **Ctrl+D**: Duplicate
- **Ctrl+C/V**: Copy/Paste
- **Alt+Drag**: Duplicate while dragging
- **Shift+Drag**: Maintain aspect ratio
- **Ctrl+Z**: Undo
- **Space+Drag**: Pan canvas

---

## Export Settings

### For Development Handoff

1. **Export as PNG**
   - 2x resolution for high-DPI screens
   - Use for mockups and presentations

2. **Export as SVG**
   - For icons and illustrations
   - Smaller file size, scalable

3. **Export Design Tokens**
   - Colors as JSON/CSS variables
   - Typography as CSS classes
   - Spacing values

4. **Export Component Specs**
   - Dimensions
   - Spacing
   - Colors
   - Typography

---

## Alternative: Use Browser Automation

If you prefer, I can use the Playwright browser automation tools to:
1. Navigate to Penpot
2. Create designs programmatically
3. Build the layout step-by-step

Would you like me to try this approach instead?

---

## Resources

- **Penpot Documentation**: https://help.penpot.app/
- **Penpot Community**: https://community.penpot.app/
- **Design System Examples**: Search for "design system" in Penpot community files

---

*This guide complements UX-DESIGN-SPEC.md*
*Last Updated: 2025-10-09*
