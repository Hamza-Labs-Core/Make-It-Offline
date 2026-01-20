# Splash & Welcome Screen Design Specification

## Design Philosophy

The splash and welcome screens follow Make-It-Offline's modern, performance-first design philosophy with:
- **Dark Theme First**: Optimized for low-light environments
- **Minimal Motion**: Smooth, purposeful animations
- **Progressive Disclosure**: Information revealed as needed
- **Performance Focus**: Instant visual feedback
- **Accessibility**: High contrast, readable text

## Visual Design

### Color Palette

#### Primary Colors
```
Brand Blue:     #0078D4  (Primary actions, accents)
Dark Blue:      #006AC1  (Pressed states)
Light Blue:     #1084E0  (Hover states)
Info Blue:      #0A3A5C  (Informational backgrounds)
```

#### Neutral Colors
```
Background:     #000000  (90% opacity - glass effect)
Surface:        #1E1E1E  (Main surfaces)
Surface Light:  #252525  (Cards, elevated surfaces)
Border:         #3A3A3A  (Dividers, borders)
Border Light:   #4A4A4A  (Hover borders)
```

#### Text Colors
```
Primary Text:   #FFFFFF  (Headlines, important text)
Secondary Text: #D0D0D0  (Body text)
Tertiary Text:  #B0B0B0  (Descriptions)
Disabled Text:  #909090  (Disabled states)
Muted Text:     #606060  (Footers, copyright)
```

#### Semantic Colors
```
Success:        #10B981  (Completion, success states)
Warning:        #F59E0B  (Warnings, non-critical issues)
Error:          #E81123  (Errors, critical issues)
Info:           #0078D4  (Information, tips)
```

### Typography

#### Font Family
```
Primary:    Inter (Avalonia.Fonts.Inter)
Fallback:   -apple-system, BlinkMacSystemFont, "Segoe UI"
```

#### Font Sizes
```
Hero:         32px  (App name in splash)
Heading 1:    28px  (Welcome title)
Heading 2:    18px  (Section headers)
Heading 3:    16px  (Card titles)
Body:         13px  (Main body text)
Small:        12px  (Captions, labels)
Tiny:         11px  (Footer, copyright)
```

#### Font Weights
```
Bold:         700   (Headlines)
SemiBold:     600   (Subheads, buttons)
Medium:       500   (Emphasized text)
Regular:      400   (Body text)
```

### Layout & Spacing

#### Splash Screen Dimensions
```
Width:        600px
Height:       400px
Position:     Center screen
Resize:       Disabled
Decorations:  None (frameless)
```

#### Welcome Screen Dimensions
```
Width:        700px
Height:       550px
Position:     Center screen
Resize:       Disabled
Decorations:  Standard
```

#### Spacing Scale
```
Tiny:         4px
Small:        8px
Medium:       12px
Default:      16px
Large:        20px
XLarge:       24px
XXLarge:      30px
Huge:         40px
```

#### Border Radius
```
Small:        4px   (Small elements)
Medium:       6px   (Cards, inputs)
Large:        8px   (Panels, dialogs)
XLarge:       16px  (Splash window)
Round:        24px  (Logo, icons)
```

### Components

#### Logo Container (Splash)
```
Size:             120x120px
Background:       #0078D4
Border Radius:    24px
Shadow:           0 4px 20px rgba(0, 120, 212, 0.6)
Icon Size:        80x80px
Icon Color:       White
```

#### Progress Bar
```
Height:           6px
Border Radius:    3px
Foreground:       #0078D4
Background:       #2D2D2D
Animation:        Pulse (opacity 0.8 → 1.0 → 0.8, 1.5s infinite)
```

#### Feature Cards (Welcome)
```
Background:       #252525
Border:           1px solid #3A3A3A
Border Radius:    8px
Padding:          12px
Hover Effect:     Scale 1.02, transform 200ms
Hover Border:     #4A4A4A
```

#### Buttons

**Primary Button:**
```
Background:       #0078D4
Foreground:       White
Padding:          14px 20px
Border Radius:    6px
Font Size:        13px
Font Weight:      600
Hover:            #1084E0
Pressed:          #006AC1
```

**Secondary Button:**
```
Background:       #2D2D2D
Foreground:       White
Border:           1px solid #4A4A4A
Padding:          14px 20px
Border Radius:    6px
Font Size:        13px
Font Weight:      600
Hover:            #3A3A3A
Pressed:          #252525
```

### Animations & Transitions

#### Splash Screen Animations

**Fade In (Window):**
```
Duration:         500ms
Easing:           Linear
From:             Opacity 0
To:               Opacity 1
```

**Fade Out (Transition):**
```
Duration:         300ms (20 steps × 15ms)
Easing:           Linear
From:             Opacity 1
To:               Opacity 0
```

**Progress Pulse:**
```
Duration:         1500ms
Iteration:        Infinite
Easing:           Linear
Keyframes:        0% → opacity 0.8
                 50% → opacity 1.0
                100% → opacity 0.8
```

#### Welcome Screen Animations

**Card Hover:**
```
Property:         Transform
Duration:         200ms
Easing:           Ease-out
Effect:           Scale 1.0 → 1.02
```

**Text Transitions:**
```
Property:         Opacity
Duration:         300ms
Easing:           Ease-in-out
```

### Effects

#### Glass Effect (Splash Background)
```
Background:       #000000 at 90% opacity
Border:           1px solid #0078D4
Shadow:           0 0 40px rgba(0, 120, 212, 0.5)
Backdrop:         Blur effect (if supported)
```

#### Logo Shadow
```
Blur:             20px
Opacity:          60%
Color:            #0078D4
Offset:           0px, 4px
```

#### Card Shadow (Welcome)
```
Blur:             8px
Opacity:          20%
Color:            #000000
Offset:           0px, 2px
```

## Component Hierarchy

### Splash Window Structure
```
Window (600×400, frameless)
└── Border (glass effect, rounded)
    └── Grid (3 rows)
        ├── Logo Section (row 0)
        │   ├── Logo (120×120)
        │   ├── App Name (32px)
        │   ├── Tagline (14px)
        │   └── Version (12px)
        ├── Progress Section (row 1)
        │   ├── Status Message (13px)
        │   ├── Progress Bar (6px)
        │   └── Progress Text (11px)
        └── Footer (row 2)
            ├── Loading Dots
            └── Copyright (11px)
```

### Welcome Window Structure
```
Window (700×550)
├── Header (80px)
│   ├── Title (28px bold)
│   └── Subtitle (14px)
├── Content (scrollable)
│   ├── Getting Started Section
│   │   ├── Section Title (18px)
│   │   └── Description (13px)
│   ├── Features Grid (2 columns)
│   │   ├── Feature Card 1 (Download)
│   │   ├── Feature Card 2 (Library)
│   │   ├── Feature Card 3 (Subscriptions)
│   │   └── Feature Card 4 (Performance)
│   ├── Setup Card (with checkbox)
│   └── Migration Card (conditional)
└── Footer (60px)
    ├── "Don't show" checkbox
    ├── Skip button
    └── Get Started button
```

## Responsive Behavior

### Splash Screen
- Fixed size (no responsive scaling)
- Always centered on screen
- Works on all display sizes 800×600+

### Welcome Screen
- Fixed size (no responsive scaling)
- Scrollable content area
- Minimum display size: 1024×768

## Accessibility

### Contrast Ratios
```
White on #0078D4:    4.7:1  (AA compliant)
White on #252525:    14.2:1 (AAA compliant)
#D0D0D0 on #1E1E1E:  8.9:1  (AAA compliant)
#B0B0B0 on #252525:  6.1:1  (AA compliant)
```

### Keyboard Navigation
- Tab order: logical flow top-to-bottom
- Focus indicators: visible outlines
- Enter/Space: activate buttons
- Escape: close windows

### Screen Readers
- All images have alt text
- Progress updates announced
- Status messages announced
- Button labels clear and descriptive

## Platform Considerations

### Windows
- Drop shadow supported
- Glass effect via transparency
- Native window chrome optional

### macOS
- Vibrancy effects possible
- Respects system appearance
- Native title bar hiding

### Linux
- Transparency varies by compositor
- Fallback to solid background
- GTK/Qt theme integration

## Design Tokens (Future)

For easier theming, consider extracting to design tokens:

```json
{
  "colors": {
    "brand": "#0078D4",
    "surface": "#252525",
    "text-primary": "#FFFFFF"
  },
  "spacing": {
    "sm": "8px",
    "md": "16px",
    "lg": "24px"
  },
  "typography": {
    "heading-1": "28px/700",
    "body": "13px/400"
  }
}
```

## Figma/Penpot Resources

Design files can be created with these specifications:
- Splash screen artboard: 600×400px
- Welcome screen artboard: 700×550px
- Component library with reusable cards, buttons
- Icon library with feature icons

## References

- **Fluent Design System**: Microsoft's design language
- **Material Design**: For card elevation and shadows
- **Apple HIG**: For macOS platform guidelines
- **Avalonia Styling**: Framework-specific considerations

## Version History

- **v1.0** (2025-01-15): Initial design specification
- Created for Make-It-Offline v0.2.0-beta

## License

Part of Make-It-Offline project. See LICENSE for details.
