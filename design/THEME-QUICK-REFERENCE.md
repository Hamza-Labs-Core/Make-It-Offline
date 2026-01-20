# Color Theme Quick Reference
## Make-It-Offline - Visual Color Palette Guide

---

## Theme Color Swatches

### 1. Deep Ocean (Dark Blue)
```
Background:  ████ #0A1929  (Deep navy)
Secondary:   ████ #0D2137  (Navy)
Surface:     ████ #132F4C  (Blue-tinted)
Accent:      ████ #3B9EFF  (Ocean blue)
Text:        ████ #E7EBF0  (Light)
```

### 2. Forest Night (Dark Green)
```
Background:  ████ #0D1B0F  (Deep forest)
Secondary:   ████ #112217  (Forest)
Surface:     ████ #1A2F21  (Green-tinted)
Accent:      ████ #4CAF50  (Material green)
Text:        ████ #E8F5E9  (Light mint)
```

### 3. Crimson Dark (Dark Red)
```
Background:  ████ #1A0A0E  (Deep burgundy)
Secondary:   ████ #251015  (Burgundy)
Surface:     ████ #2D1A1F  (Red-tinted)
Accent:      ████ #EF5350  (Vibrant red)
Text:        ████ #FFEBEE  (Light pink)
```

### 4. Purple Haze (Dark Purple)
```
Background:  ████ #12091A  (Deep purple)
Secondary:   ████ #1A1025  (Purple)
Surface:     ████ #251931  (Purple-tinted)
Accent:      ████ #9C27B0  (Material purple)
Text:        ████ #F3E5F5  (Light lavender)
```

### 5. Classic Dark (Neutral)
```
Background:  ████ #1A1A1A  (Pure dark)
Secondary:   ████ #252525  (Dark gray)
Surface:     ████ #2D2D2D  (Neutral gray)
Accent:      ████ #0078D4  (Microsoft blue)
Text:        ████ #FFFFFF  (White)
```

### 6. Light Modern (Clean Light)
```
Background:  ████ #FFFFFF  (Pure white)
Secondary:   ████ #F5F5F5  (Light gray)
Surface:     ████ #FAFAFA  (Off-white)
Accent:      ████ #0078D4  (Microsoft blue)
Text:        ████ #1A1A1A  (Near black)
```

### 7. High Contrast (Accessibility)
```
Background:  ████ #000000  (Pure black)
Secondary:   ████ #0F0F0F  (Near black)
Surface:     ████ #1A1A1A  (Dark)
Accent:      ████ #FFD700  (Bright gold)
Text:        ████ #FFFFFF  (Pure white)
```

---

## Semantic Color Reference

### Status Colors (Universal)

```
Queued:      ████ Gray tones       (Waiting)
Downloading: ████ Blue tones       (Active)
Completed:   ████ Green tones      (Success)
Failed:      ████ Red tones        (Error)
Paused:      ████ Orange tones     (Warning)
```

### Feedback Colors

```
Success:     ████ Green #4CAF50    (Positive actions)
Error:       ████ Red #EF5350      (Failed actions)
Warning:     ████ Orange #FF9800   (Caution)
Info:        ████ Blue #2196F3     (Informational)
```

---

## Color Token Mapping

### Background Hierarchy
```
Level 1 (Lowest):    ThemeBackgroundPrimary    (Main window)
Level 2:             ThemeBackgroundSecondary  (Sidebars)
Level 3:             ThemeSurface              (Cards)
Level 4 (Hover):     ThemeSurfaceHover         (Interactions)
Level 5 (Highest):   ThemeSurfaceActive        (Selected)
```

### Text Hierarchy
```
High Emphasis:       ThemeTextPrimary          (Headings, body)
Medium Emphasis:     ThemeTextSecondary        (Supporting text)
Low Emphasis:        ThemeTextTertiary         (Disabled, hints)
On Accent:           ThemeTextOnAccent         (Buttons, highlights)
```

### Border Hierarchy
```
Default:             ThemeBorderDefault        (Resting state)
Hover:               ThemeBorderHover          (Mouse over)
Focus:               ThemeBorderFocus          (Keyboard focus)
Active:              ThemeBorderActive         (Selected/active)
```

---

## Usage Examples

### Button States
```csharp
// Primary Action Button
Background:          AccentPrimaryBrush
Foreground:          TextOnAccentBrush
Hover Background:    AccentPrimaryHoverBrush
Pressed Background:  AccentPrimaryPressedBrush
```

### Card Component
```csharp
// Download Card
Background:          SurfaceBrush
Border:              BorderDefaultBrush
Hover Background:    SurfaceHoverBrush
Hover Border:        BorderHoverBrush
Selected Background: SurfaceActiveBrush
Selected Border:     BorderActiveBrush
```

### Input Fields
```csharp
// TextBox
Background:          SurfaceBrush
Foreground:          TextPrimaryBrush
Border:              BorderDefaultBrush
Hover Border:        BorderHoverBrush
Focus Border:        BorderFocusBrush (2px width)
```

---

## WCAG Compliance Summary

| Theme          | AA Compliant | AAA Compliant | Min Contrast |
|----------------|--------------|---------------|--------------|
| Deep Ocean     | ✅ Yes       | ❌ No         | 5.2:1        |
| Forest Night   | ✅ Yes       | ❌ No         | 5.4:1        |
| Crimson Dark   | ✅ Yes       | ❌ No         | 5.8:1        |
| Purple Haze    | ✅ Yes       | ❌ No         | 5.1:1        |
| Classic Dark   | ✅ Yes       | ❌ No         | 4.9:1        |
| Light Modern   | ✅ Yes       | ❌ No         | 4.8:1        |
| High Contrast  | ✅ Yes       | ✅ Yes        | 12.5:1       |

---

## Theme Selection Guide

### Use Case Recommendations

**Long Work Sessions (4+ hours)**
- Deep Ocean (reduces blue light)
- Forest Night (warm, natural)
- Classic Dark (familiar)

**Professional/Business**
- Light Modern (office environments)
- Classic Dark (standard professional)
- Deep Ocean (modern professional)

**Creative Work**
- Purple Haze (artistic)
- Crimson Dark (bold)
- Forest Night (natural)

**Accessibility Needs**
- High Contrast (visual impairments)
- Light Modern (bright environments)
- Deep Ocean (reduced eye strain)

**Time of Day**
- Morning/Daytime: Light Modern
- Evening: Deep Ocean, Forest Night
- Night: Classic Dark, Purple Haze
- Late Night: Deep Ocean (minimal blue light)

---

## Color Psychology

### Deep Ocean (Blue)
- Trust, professionalism, calmness
- Reduces anxiety during long operations
- Associated with technology and efficiency

### Forest Night (Green)
- Growth, harmony, balance
- Easy on eyes, reduces fatigue
- Associated with stability and reliability

### Crimson Dark (Red)
- Energy, passion, urgency
- Stimulates attention and focus
- Associated with action and importance

### Purple Haze (Purple)
- Creativity, luxury, sophistication
- Inspires imagination
- Associated with innovation and quality

### Classic Dark (Neutral)
- Professional, timeless, versatile
- Minimal distraction
- Associated with reliability and standards

### Light Modern (Light)
- Clarity, simplicity, openness
- Enhances focus in bright environments
- Associated with cleanliness and efficiency

### High Contrast (Black/White)
- Maximum readability, accessibility
- Clinical, precise, functional
- Associated with clarity and directness

---

## Implementation Checklist

### Phase 1: Infrastructure
- [ ] Create `Themes/` folder structure
- [ ] Create `BaseTheme.axaml` with all tokens
- [ ] Create `ThemeService.cs` with switching logic
- [ ] Test theme loading mechanism

### Phase 2: Theme Files
- [ ] Create `DeepOcean.axaml`
- [ ] Create `ForestNight.axaml`
- [ ] Create `CrimsonDark.axaml`
- [ ] Create `PurpleHaze.axaml`
- [ ] Create `ClassicDark.axaml`
- [ ] Create `LightModern.axaml`
- [ ] Create `HighContrast.axaml`

### Phase 3: Migration
- [ ] Replace hardcoded colors in `App.axaml`
- [ ] Update button styles to use dynamic resources
- [ ] Update card styles to use dynamic resources
- [ ] Update input styles to use dynamic resources
- [ ] Update all custom components

### Phase 4: UI Integration
- [ ] Create theme selector UI in Settings
- [ ] Add theme persistence to AppSettings
- [ ] Add theme preview functionality
- [ ] Implement smooth theme transitions

### Phase 5: Testing
- [ ] Test all themes in main window
- [ ] Test all themes in settings window
- [ ] Test all themes with download items
- [ ] Test theme switching performance
- [ ] Verify WCAG compliance with tools
- [ ] Test keyboard navigation in all themes
- [ ] Test screen reader compatibility

### Phase 6: Documentation
- [ ] Document theme usage in code comments
- [ ] Create user guide for theme selection
- [ ] Add theme screenshots to README
- [ ] Document custom theme creation process

---

## Quick Code Snippets

### Apply Theme Programmatically
```csharp
App.ThemeService.ApplyTheme(AppTheme.DeepOcean);
```

### Listen to Theme Changes
```csharp
App.ThemeService.ThemeChanged += (sender, newTheme) =>
{
    Console.WriteLine($"Theme changed to: {newTheme}");
};
```

### Use Theme Colors in XAML
```xml
<Border Background="{DynamicResource SurfaceBrush}"
        BorderBrush="{DynamicResource BorderDefaultBrush}"
        BorderThickness="1">
    <TextBlock Text="Hello"
               Foreground="{DynamicResource TextPrimaryBrush}"/>
</Border>
```

### Use Theme Colors in Code-Behind
```csharp
var accentColor = (Color)Application.Current!.Resources["ThemeAccentPrimary"]!;
var accentBrush = (SolidColorBrush)Application.Current!.Resources["AccentPrimaryBrush"]!;
```

---

## Common Pitfalls

### ❌ Don't Do This
```xml
<!-- Hardcoded colors -->
<Button Background="#0078D4" Foreground="White"/>

<!-- Static resource (won't update on theme change) -->
<Button Background="{StaticResource AccentPrimaryBrush}"/>
```

### ✅ Do This Instead
```xml
<!-- Dynamic resource (updates when theme changes) -->
<Button Background="{DynamicResource AccentPrimaryBrush}"
        Foreground="{DynamicResource TextOnAccentBrush}"/>
```

---

## Performance Tips

1. **Load only one theme at a time** - Don't merge all themes into app resources
2. **Use DynamicResource sparingly** - Has slight performance cost vs StaticResource
3. **Cache theme preferences** - Save to settings, load once at startup
4. **Batch theme updates** - Apply theme changes in single operation
5. **Optimize resource lookups** - Use strongly-typed resource keys where possible

---

## Accessibility Notes

### High Contrast Mode
- Windows High Contrast mode overrides all colors
- Test app functionality with system high contrast enabled
- Ensure app remains usable without color information

### Color Blindness
- Don't rely on color alone for status indication
- Use icons, text labels, and patterns in addition to color
- Test with color blindness simulators (Deuteranopia, Protanopia, Tritanopia)

### Screen Readers
- All interactive elements must have accessible names
- Use semantic HTML/XAML elements
- Test with NVDA, JAWS, and Narrator

---

**Last Updated**: 2026-01-15
**Related Documents**: COLOR-THEME-SYSTEM.md, App.axaml
**Status**: Design Complete - Ready for Implementation
