# Theme System Implementation Example
## Make-It-Offline - Complete Working Example

This document provides complete, copy-paste ready code for implementing the color theme system.

---

## File Structure

```
src/MakeItOffline/
├── Themes/
│   ├── BaseTheme.axaml
│   ├── Dark/
│   │   ├── DeepOcean.axaml
│   │   ├── ForestNight.axaml
│   │   ├── CrimsonDark.axaml
│   │   ├── PurpleHaze.axaml
│   │   └── ClassicDark.axaml
│   └── Light/
│       ├── LightModern.axaml
│       └── HighContrast.axaml
├── Services/
│   └── ThemeService.cs
├── ViewModels/
│   └── ThemeSettingsViewModel.cs
├── Views/
│   └── ThemeSettingsView.axaml
└── App.axaml (updated)
```

---

## 1. BaseTheme.axaml (Complete)

**Location**: `src/MakeItOffline/Themes/BaseTheme.axaml`

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- ================================
         COLOR TOKENS
         Override these in theme files
         ================================ -->

    <!-- Background Colors -->
    <Color x:Key="ThemeBackgroundPrimary">#1A1A1A</Color>
    <Color x:Key="ThemeBackgroundSecondary">#252525</Color>
    <Color x:Key="ThemeSurface">#2D2D2D</Color>
    <Color x:Key="ThemeSurfaceHover">#3A3A3A</Color>
    <Color x:Key="ThemeSurfaceActive">#474747</Color>

    <!-- Accent Colors -->
    <Color x:Key="ThemeAccentPrimary">#0078D4</Color>
    <Color x:Key="ThemeAccentPrimaryHover">#1084E0</Color>
    <Color x:Key="ThemeAccentPrimaryPressed">#006AC1</Color>
    <Color x:Key="ThemeAccentSecondary">#00A4EF</Color>
    <Color x:Key="ThemeAccentSecondaryHover">#33B7F2</Color>

    <!-- Text Colors -->
    <Color x:Key="ThemeTextPrimary">#FFFFFF</Color>
    <Color x:Key="ThemeTextSecondary">#B0B0B0</Color>
    <Color x:Key="ThemeTextTertiary">#808080</Color>
    <Color x:Key="ThemeTextOnAccent">#FFFFFF</Color>

    <!-- Border Colors -->
    <Color x:Key="ThemeBorderDefault">#3A3A3A</Color>
    <Color x:Key="ThemeBorderHover">#4A4A4A</Color>
    <Color x:Key="ThemeBorderFocus">#0078D4</Color>
    <Color x:Key="ThemeBorderActive">#00A4EF</Color>

    <!-- Semantic Colors -->
    <Color x:Key="ThemeSuccess">#4CAF50</Color>
    <Color x:Key="ThemeSuccessHover">#5FBF63</Color>
    <Color x:Key="ThemeError">#EF5350</Color>
    <Color x:Key="ThemeErrorHover">#F26663</Color>
    <Color x:Key="ThemeWarning">#FF9800</Color>
    <Color x:Key="ThemeWarningHover">#FFA726</Color>
    <Color x:Key="ThemeInfo">#2196F3</Color>
    <Color x:Key="ThemeInfoHover">#42A5F5</Color>

    <!-- Status Colors (Download Manager Specific) -->
    <Color x:Key="ThemeStatusQueued">#9E9E9E</Color>
    <Color x:Key="ThemeStatusDownloading">#2196F3</Color>
    <Color x:Key="ThemeStatusCompleted">#4CAF50</Color>
    <Color x:Key="ThemeStatusFailed">#EF5350</Color>
    <Color x:Key="ThemeStatusPaused">#FF9800</Color>

    <!-- ================================
         BRUSH RESOURCES
         Use these in styles/templates
         ================================ -->

    <!-- Background Brushes -->
    <SolidColorBrush x:Key="BackgroundPrimaryBrush" Color="{DynamicResource ThemeBackgroundPrimary}"/>
    <SolidColorBrush x:Key="BackgroundSecondaryBrush" Color="{DynamicResource ThemeBackgroundSecondary}"/>
    <SolidColorBrush x:Key="SurfaceBrush" Color="{DynamicResource ThemeSurface}"/>
    <SolidColorBrush x:Key="SurfaceHoverBrush" Color="{DynamicResource ThemeSurfaceHover}"/>
    <SolidColorBrush x:Key="SurfaceActiveBrush" Color="{DynamicResource ThemeSurfaceActive}"/>

    <!-- Accent Brushes -->
    <SolidColorBrush x:Key="AccentPrimaryBrush" Color="{DynamicResource ThemeAccentPrimary}"/>
    <SolidColorBrush x:Key="AccentPrimaryHoverBrush" Color="{DynamicResource ThemeAccentPrimaryHover}"/>
    <SolidColorBrush x:Key="AccentPrimaryPressedBrush" Color="{DynamicResource ThemeAccentPrimaryPressed}"/>
    <SolidColorBrush x:Key="AccentSecondaryBrush" Color="{DynamicResource ThemeAccentSecondary}"/>
    <SolidColorBrush x:Key="AccentSecondaryHoverBrush" Color="{DynamicResource ThemeAccentSecondaryHover}"/>

    <!-- Text Brushes -->
    <SolidColorBrush x:Key="TextPrimaryBrush" Color="{DynamicResource ThemeTextPrimary}"/>
    <SolidColorBrush x:Key="TextSecondaryBrush" Color="{DynamicResource ThemeTextSecondary}"/>
    <SolidColorBrush x:Key="TextTertiaryBrush" Color="{DynamicResource ThemeTextTertiary}"/>
    <SolidColorBrush x:Key="TextOnAccentBrush" Color="{DynamicResource ThemeTextOnAccent}"/>

    <!-- Border Brushes -->
    <SolidColorBrush x:Key="BorderDefaultBrush" Color="{DynamicResource ThemeBorderDefault}"/>
    <SolidColorBrush x:Key="BorderHoverBrush" Color="{DynamicResource ThemeBorderHover}"/>
    <SolidColorBrush x:Key="BorderFocusBrush" Color="{DynamicResource ThemeBorderFocus}"/>
    <SolidColorBrush x:Key="BorderActiveBrush" Color="{DynamicResource ThemeBorderActive}"/>

    <!-- Semantic Brushes -->
    <SolidColorBrush x:Key="SuccessBrush" Color="{DynamicResource ThemeSuccess}"/>
    <SolidColorBrush x:Key="SuccessHoverBrush" Color="{DynamicResource ThemeSuccessHover}"/>
    <SolidColorBrush x:Key="ErrorBrush" Color="{DynamicResource ThemeError}"/>
    <SolidColorBrush x:Key="ErrorHoverBrush" Color="{DynamicResource ThemeErrorHover}"/>
    <SolidColorBrush x:Key="WarningBrush" Color="{DynamicResource ThemeWarning}"/>
    <SolidColorBrush x:Key="WarningHoverBrush" Color="{DynamicResource ThemeWarningHover}"/>
    <SolidColorBrush x:Key="InfoBrush" Color="{DynamicResource ThemeInfo}"/>
    <SolidColorBrush x:Key="InfoHoverBrush" Color="{DynamicResource ThemeInfoHover}"/>

    <!-- Status Brushes -->
    <SolidColorBrush x:Key="StatusQueuedBrush" Color="{DynamicResource ThemeStatusQueued}"/>
    <SolidColorBrush x:Key="StatusDownloadingBrush" Color="{DynamicResource ThemeStatusDownloading}"/>
    <SolidColorBrush x:Key="StatusCompletedBrush" Color="{DynamicResource ThemeStatusCompleted}"/>
    <SolidColorBrush x:Key="StatusFailedBrush" Color="{DynamicResource ThemeStatusFailed}"/>
    <SolidColorBrush x:Key="StatusPausedBrush" Color="{DynamicResource ThemeStatusPaused}"/>

</ResourceDictionary>
```

---

## 2. Example Theme: DeepOcean.axaml

**Location**: `src/MakeItOffline/Themes/Dark/DeepOcean.axaml`

```xml
<ResourceDictionary xmlns="https://github.com/avaloniaui"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- Merge Base Theme -->
    <ResourceDictionary.MergedDictionaries>
        <ResourceInclude Source="../BaseTheme.axaml"/>
    </ResourceDictionary.MergedDictionaries>

    <!-- Override Color Tokens -->
    <Color x:Key="ThemeBackgroundPrimary">#0A1929</Color>
    <Color x:Key="ThemeBackgroundSecondary">#0D2137</Color>
    <Color x:Key="ThemeSurface">#132F4C</Color>
    <Color x:Key="ThemeSurfaceHover">#1A3A5C</Color>
    <Color x:Key="ThemeSurfaceActive">#204669</Color>

    <Color x:Key="ThemeAccentPrimary">#3B9EFF</Color>
    <Color x:Key="ThemeAccentPrimaryHover">#5AAFFF</Color>
    <Color x:Key="ThemeAccentPrimaryPressed">#2B8EEF</Color>
    <Color x:Key="ThemeAccentSecondary">#66B2FF</Color>
    <Color x:Key="ThemeAccentSecondaryHover">#80C2FF</Color>

    <Color x:Key="ThemeTextPrimary">#E7EBF0</Color>
    <Color x:Key="ThemeTextSecondary">#B0BAC9</Color>
    <Color x:Key="ThemeTextTertiary">#6B7A90</Color>
    <Color x:Key="ThemeTextOnAccent">#FFFFFF</Color>

    <Color x:Key="ThemeBorderDefault">#1F3A54</Color>
    <Color x:Key="ThemeBorderHover">#2D4A64</Color>
    <Color x:Key="ThemeBorderFocus">#3B9EFF</Color>
    <Color x:Key="ThemeBorderActive">#66B2FF</Color>

    <!-- Semantic colors remain the same -->

</ResourceDictionary>
```

---

## 3. ThemeService.cs (Complete)

**Location**: `src/MakeItOffline/Services/ThemeService.cs`

```csharp
using Avalonia;
using Avalonia.Styling;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.Services
{
    /// <summary>
    /// Available application themes
    /// </summary>
    public enum AppTheme
    {
        DeepOcean,
        ForestNight,
        CrimsonDark,
        PurpleHaze,
        ClassicDark,
        LightModern,
        HighContrast
    }

    /// <summary>
    /// Theme metadata for display purposes
    /// </summary>
    public record ThemeInfo(
        AppTheme Theme,
        string DisplayName,
        string Description,
        string Category,
        bool IsLight
    );

    /// <summary>
    /// Manages application theme switching and persistence
    /// </summary>
    public class ThemeService
    {
        private static readonly Dictionary<AppTheme, string> ThemePaths = new()
        {
            { AppTheme.DeepOcean, "avares://MakeItOffline.Avalonia/Themes/Dark/DeepOcean.axaml" },
            { AppTheme.ForestNight, "avares://MakeItOffline.Avalonia/Themes/Dark/ForestNight.axaml" },
            { AppTheme.CrimsonDark, "avares://MakeItOffline.Avalonia/Themes/Dark/CrimsonDark.axaml" },
            { AppTheme.PurpleHaze, "avares://MakeItOffline.Avalonia/Themes/Dark/PurpleHaze.axaml" },
            { AppTheme.ClassicDark, "avares://MakeItOffline.Avalonia/Themes/Dark/ClassicDark.axaml" },
            { AppTheme.LightModern, "avares://MakeItOffline.Avalonia/Themes/Light/LightModern.axaml" },
            { AppTheme.HighContrast, "avares://MakeItOffline.Avalonia/Themes/Light/HighContrast.axaml" }
        };

        private static readonly Dictionary<AppTheme, ThemeInfo> ThemeMetadata = new()
        {
            { AppTheme.DeepOcean, new ThemeInfo(
                AppTheme.DeepOcean,
                "Deep Ocean",
                "Dark blue tones - Professional and calm, reduces eye strain",
                "Dark",
                false
            )},
            { AppTheme.ForestNight, new ThemeInfo(
                AppTheme.ForestNight,
                "Forest Night",
                "Dark green tones - Natural and calming, warm dark theme",
                "Dark",
                false
            )},
            { AppTheme.CrimsonDark, new ThemeInfo(
                AppTheme.CrimsonDark,
                "Crimson Dark",
                "Dark red accents - Bold and energetic, distinctive appearance",
                "Dark",
                false
            )},
            { AppTheme.PurpleHaze, new ThemeInfo(
                AppTheme.PurpleHaze,
                "Purple Haze",
                "Dark purple tones - Creative and modern, sophisticated style",
                "Dark",
                false
            )},
            { AppTheme.ClassicDark, new ThemeInfo(
                AppTheme.ClassicDark,
                "Classic Dark",
                "Neutral dark - Professional default, familiar interface",
                "Dark",
                false
            )},
            { AppTheme.LightModern, new ThemeInfo(
                AppTheme.LightModern,
                "Light Modern",
                "Clean light theme - Bright and fresh, ideal for offices",
                "Light",
                true
            )},
            { AppTheme.HighContrast, new ThemeInfo(
                AppTheme.HighContrast,
                "High Contrast",
                "Maximum accessibility - Enhanced readability, visual assistance",
                "Light",
                true
            )}
        };

        private AppTheme _currentTheme = AppTheme.ClassicDark;
        private const string ThemeResourceKey = "AppTheme";

        /// <summary>
        /// Gets the currently active theme
        /// </summary>
        public AppTheme CurrentTheme => _currentTheme;

        /// <summary>
        /// Event raised when the theme changes
        /// </summary>
        public event EventHandler<AppTheme>? ThemeChanged;

        /// <summary>
        /// Applies the specified theme to the application
        /// </summary>
        /// <param name="theme">The theme to apply</param>
        public void ApplyTheme(AppTheme theme)
        {
            if (_currentTheme == theme)
                return;

            var app = Application.Current;
            if (app == null)
                throw new InvalidOperationException("Application.Current is null");

            _currentTheme = theme;

            // Set base theme variant (Light or Dark)
            var themeInfo = ThemeMetadata[theme];
            app.RequestedThemeVariant = themeInfo.IsLight ? ThemeVariant.Light : ThemeVariant.Dark;

            // Load theme resource dictionary
            var themeUri = new Uri(ThemePaths[theme]);
            var themeResources = new Avalonia.Markup.Xaml.Styling.ResourceInclude(themeUri)
            {
                Source = themeUri
            };

            // Remove old theme dictionary if exists
            var existingTheme = app.Resources.MergedDictionaries
                .FirstOrDefault(d => d is Avalonia.Markup.Xaml.Styling.ResourceInclude ri &&
                                     ThemePaths.Values.Contains(ri.Source?.ToString() ?? ""));

            if (existingTheme != null)
            {
                app.Resources.MergedDictionaries.Remove(existingTheme);
            }

            // Add new theme dictionary
            app.Resources.MergedDictionaries.Add(themeResources);

            // Raise event
            ThemeChanged?.Invoke(this, theme);
        }

        /// <summary>
        /// Gets all available themes with metadata
        /// </summary>
        public List<ThemeInfo> GetAvailableThemes()
        {
            return ThemeMetadata.Values.ToList();
        }

        /// <summary>
        /// Gets themes filtered by category
        /// </summary>
        public List<ThemeInfo> GetThemesByCategory(string category)
        {
            return ThemeMetadata.Values
                .Where(t => t.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>
        /// Gets metadata for a specific theme
        /// </summary>
        public ThemeInfo GetThemeInfo(AppTheme theme)
        {
            return ThemeMetadata[theme];
        }

        /// <summary>
        /// Checks if a theme is a light theme
        /// </summary>
        public bool IsLightTheme(AppTheme theme)
        {
            return ThemeMetadata[theme].IsLight;
        }
    }
}
```

---

## 4. Updated App.axaml.cs

**Location**: `src/MakeItOffline/App.axaml.cs`

```csharp
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MakeItOffline.Avalonia.Services;
using MakeItOffline.Avalonia.ViewModels;
using MakeItOffline.Avalonia.Views;

namespace MakeItOffline.Avalonia
{
    public partial class App : Application
    {
        // Static theme service accessible throughout the app
        public static ThemeService ThemeService { get; private set; } = new();

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);

            // Apply default theme (or load from settings)
            ApplyDefaultTheme();
        }

        private void ApplyDefaultTheme()
        {
            // TODO: Load saved theme from settings
            // For now, apply Classic Dark as default
            ThemeService.ApplyTheme(AppTheme.ClassicDark);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow
                {
                    DataContext = new MainWindowViewModel()
                };
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
```

---

## 5. Theme Settings ViewModel

**Location**: `src/MakeItOffline/ViewModels/ThemeSettingsViewModel.cs`

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Services;
using System.Collections.Generic;
using System.Linq;

namespace MakeItOffline.Avalonia.ViewModels
{
    public partial class ThemeSettingsViewModel : ViewModelBase
    {
        private readonly ThemeService _themeService;

        [ObservableProperty]
        private List<ThemeInfo> _availableThemes;

        [ObservableProperty]
        private ThemeInfo _selectedTheme;

        [ObservableProperty]
        private List<ThemeInfo> _darkThemes;

        [ObservableProperty]
        private List<ThemeInfo> _lightThemes;

        public ThemeSettingsViewModel()
        {
            _themeService = App.ThemeService;

            // Load available themes
            _availableThemes = _themeService.GetAvailableThemes();
            _darkThemes = _themeService.GetThemesByCategory("Dark");
            _lightThemes = _themeService.GetThemesByCategory("Light");

            // Set current theme
            var currentTheme = _themeService.CurrentTheme;
            _selectedTheme = _themeService.GetThemeInfo(currentTheme);
        }

        partial void OnSelectedThemeChanged(ThemeInfo value)
        {
            if (value != null)
            {
                _themeService.ApplyTheme(value.Theme);
            }
        }

        [RelayCommand]
        private void SelectTheme(ThemeInfo themeInfo)
        {
            SelectedTheme = themeInfo;
        }
    }
}
```

---

## 6. Theme Settings View

**Location**: `src/MakeItOffline/Views/ThemeSettingsView.axaml`

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:MakeItOffline.Avalonia.ViewModels"
             x:Class="MakeItOffline.Avalonia.Views.ThemeSettingsView"
             x:DataType="vm:ThemeSettingsViewModel">

    <ScrollViewer>
        <StackPanel Spacing="16" Margin="16">

            <!-- Header -->
            <TextBlock Text="Appearance"
                       Classes="SectionHeader"
                       FontSize="18"
                       FontWeight="SemiBold"
                       Foreground="{DynamicResource TextPrimaryBrush}"/>

            <TextBlock Text="Customize the visual appearance of Make-It-Offline"
                       Classes="SectionDesc"
                       Foreground="{DynamicResource TextSecondaryBrush}"/>

            <!-- Current Theme Display -->
            <Border Background="{DynamicResource SurfaceBrush}"
                    BorderBrush="{DynamicResource BorderDefaultBrush}"
                    BorderThickness="1"
                    CornerRadius="8"
                    Padding="16">
                <StackPanel Spacing="8">
                    <TextBlock Text="Current Theme"
                               FontSize="13"
                               FontWeight="SemiBold"
                               Foreground="{DynamicResource TextPrimaryBrush}"/>
                    <TextBlock Text="{Binding SelectedTheme.DisplayName}"
                               FontSize="16"
                               FontWeight="Bold"
                               Foreground="{DynamicResource AccentPrimaryBrush}"/>
                    <TextBlock Text="{Binding SelectedTheme.Description}"
                               FontSize="12"
                               TextWrapping="Wrap"
                               Foreground="{DynamicResource TextSecondaryBrush}"/>
                </StackPanel>
            </Border>

            <!-- Dark Themes Section -->
            <TextBlock Text="Dark Themes"
                       Classes="SectionHeader"
                       Margin="0,16,0,0"
                       Foreground="{DynamicResource TextPrimaryBrush}"/>

            <ItemsControl ItemsSource="{Binding DarkThemes}">
                <ItemsControl.ItemsPanel>
                    <ItemsPanelTemplate>
                        <UniformGrid Columns="2" />
                    </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border Classes="CardCompact"
                                Margin="4"
                                Cursor="Hand">
                            <Border.Styles>
                                <Style Selector="Border:pointerover">
                                    <Setter Property="Background" Value="{DynamicResource SurfaceHoverBrush}"/>
                                    <Setter Property="BorderBrush" Value="{DynamicResource BorderHoverBrush}"/>
                                </Style>
                            </Border.Styles>
                            <Interaction.Behaviors>
                                <EventTriggerBehavior EventName="Tapped">
                                    <InvokeCommandAction Command="{Binding $parent[ItemsControl].((vm:ThemeSettingsViewModel)DataContext).SelectThemeCommand}"
                                                       CommandParameter="{Binding}"/>
                                </EventTriggerBehavior>
                            </Interaction.Behaviors>
                            <StackPanel Spacing="6">
                                <TextBlock Text="{Binding DisplayName}"
                                           FontWeight="SemiBold"
                                           Foreground="{DynamicResource TextPrimaryBrush}"/>
                                <TextBlock Text="{Binding Description}"
                                           FontSize="11"
                                           TextWrapping="Wrap"
                                           Foreground="{DynamicResource TextSecondaryBrush}"/>
                            </StackPanel>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>

            <!-- Light Themes Section -->
            <TextBlock Text="Light Themes"
                       Classes="SectionHeader"
                       Margin="0,16,0,0"
                       Foreground="{DynamicResource TextPrimaryBrush}"/>

            <ItemsControl ItemsSource="{Binding LightThemes}">
                <ItemsControl.ItemsPanel>
                    <ItemsPanelTemplate>
                        <UniformGrid Columns="2" />
                    </ItemsPanelTemplate>
                </ItemsControl.ItemsPanel>
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border Classes="CardCompact"
                                Margin="4"
                                Cursor="Hand">
                            <Border.Styles>
                                <Style Selector="Border:pointerover">
                                    <Setter Property="Background" Value="{DynamicResource SurfaceHoverBrush}"/>
                                    <Setter Property="BorderBrush" Value="{DynamicResource BorderHoverBrush}"/>
                                </Style>
                            </Border.Styles>
                            <Interaction.Behaviors>
                                <EventTriggerBehavior EventName="Tapped">
                                    <InvokeCommandAction Command="{Binding $parent[ItemsControl].((vm:ThemeSettingsViewModel)DataContext).SelectThemeCommand}"
                                                       CommandParameter="{Binding}"/>
                                </EventTriggerBehavior>
                            </Interaction.Behaviors>
                            <StackPanel Spacing="6">
                                <TextBlock Text="{Binding DisplayName}"
                                           FontWeight="SemiBold"
                                           Foreground="{DynamicResource TextPrimaryBrush}"/>
                                <TextBlock Text="{Binding Description}"
                                           FontSize="11"
                                           TextWrapping="Wrap"
                                           Foreground="{DynamicResource TextSecondaryBrush}"/>
                            </StackPanel>
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>

            <!-- Theme Preview (Future Enhancement) -->
            <Border Background="{DynamicResource SurfaceBrush}"
                    BorderBrush="{DynamicResource BorderDefaultBrush}"
                    BorderThickness="1"
                    CornerRadius="8"
                    Padding="16"
                    Margin="0,16,0,0">
                <StackPanel Spacing="8">
                    <TextBlock Text="Theme Preview"
                               FontSize="13"
                               FontWeight="SemiBold"
                               Foreground="{DynamicResource TextPrimaryBrush}"/>

                    <!-- Sample UI Elements -->
                    <StackPanel Spacing="8" Orientation="Horizontal">
                        <Button Content="Primary" Classes="PrimaryButton"/>
                        <Button Content="Secondary" Classes="SecondaryButton"/>
                        <Button Content="Success" Background="{DynamicResource SuccessBrush}" Foreground="White"/>
                        <Button Content="Error" Background="{DynamicResource ErrorBrush}" Foreground="White"/>
                    </StackPanel>

                    <TextBox Text="Sample input text"
                             Classes="DarkTextBox"
                             Watermark="Enter text..."/>

                    <ProgressBar Value="65"
                                 Minimum="0"
                                 Maximum="100"
                                 Height="8"/>
                </StackPanel>
            </Border>

        </StackPanel>
    </ScrollViewer>

</UserControl>
```

---

## 7. Migrating Existing Styles

### Before (Hardcoded Colors)

```xml
<Style Selector="Button.PrimaryButton">
    <Setter Property="Background" Value="#0078D4"/>
    <Setter Property="Foreground" Value="White"/>
</Style>

<Style Selector="Button.PrimaryButton:pointerover /template/ ContentPresenter">
    <Setter Property="Background" Value="#1084E0"/>
</Style>
```

### After (Dynamic Theme Resources)

```xml
<Style Selector="Button.PrimaryButton">
    <Setter Property="Background" Value="{DynamicResource AccentPrimaryBrush}"/>
    <Setter Property="Foreground" Value="{DynamicResource TextOnAccentBrush}"/>
</Style>

<Style Selector="Button.PrimaryButton:pointerover /template/ ContentPresenter">
    <Setter Property="Background" Value="{DynamicResource AccentPrimaryHoverBrush}"/>
</Style>
```

---

## 8. Usage in Custom Components

### XAML Usage

```xml
<Border Background="{DynamicResource SurfaceBrush}"
        BorderBrush="{DynamicResource BorderDefaultBrush}"
        BorderThickness="1"
        CornerRadius="8">

    <StackPanel>
        <TextBlock Text="Download Manager"
                   Foreground="{DynamicResource TextPrimaryBrush}"
                   FontSize="16"
                   FontWeight="SemiBold"/>

        <TextBlock Text="Manage your downloads"
                   Foreground="{DynamicResource TextSecondaryBrush}"
                   FontSize="12"/>

        <Button Content="Start Download"
                Background="{DynamicResource AccentPrimaryBrush}"
                Foreground="{DynamicResource TextOnAccentBrush}"/>
    </StackPanel>

</Border>
```

### Code-Behind Usage

```csharp
// Get color from current theme
var accentColor = (Color)Application.Current!.Resources["ThemeAccentPrimary"]!;

// Get brush from current theme
var accentBrush = (SolidColorBrush)Application.Current!.Resources["AccentPrimaryBrush"]!;

// Apply to control
myButton.Background = accentBrush;
```

---

## 9. Settings Integration

### AppSettings Model

```csharp
public class AppSettings
{
    public AppTheme SelectedTheme { get; set; } = AppTheme.ClassicDark;

    // ... other settings
}
```

### Load/Save Theme

```csharp
// Load theme on app startup
var settings = settingsService.LoadSettings();
App.ThemeService.ApplyTheme(settings.SelectedTheme);

// Save theme when changed
App.ThemeService.ThemeChanged += (sender, newTheme) =>
{
    var settings = settingsService.LoadSettings();
    settings.SelectedTheme = newTheme;
    settingsService.SaveSettings(settings);
};
```

---

## 10. Testing Example

### Unit Test for ThemeService

```csharp
using Xunit;
using MakeItOffline.Avalonia.Services;

public class ThemeServiceTests
{
    [Fact]
    public void ApplyTheme_ChangesCurrentTheme()
    {
        // Arrange
        var themeService = new ThemeService();
        var expectedTheme = AppTheme.DeepOcean;

        // Act
        themeService.ApplyTheme(expectedTheme);

        // Assert
        Assert.Equal(expectedTheme, themeService.CurrentTheme);
    }

    [Fact]
    public void ThemeChanged_EventRaised()
    {
        // Arrange
        var themeService = new ThemeService();
        AppTheme? raisedTheme = null;
        themeService.ThemeChanged += (sender, theme) => raisedTheme = theme;

        // Act
        themeService.ApplyTheme(AppTheme.ForestNight);

        // Assert
        Assert.Equal(AppTheme.ForestNight, raisedTheme);
    }

    [Fact]
    public void GetAvailableThemes_ReturnsAllThemes()
    {
        // Arrange
        var themeService = new ThemeService();

        // Act
        var themes = themeService.GetAvailableThemes();

        // Assert
        Assert.Equal(7, themes.Count);
    }
}
```

---

## 11. Complete Folder Creation Script

### PowerShell Script (Windows)

```powershell
# Navigate to project root
cd src/MakeItOffline

# Create theme folder structure
New-Item -ItemType Directory -Path "Themes" -Force
New-Item -ItemType Directory -Path "Themes/Dark" -Force
New-Item -ItemType Directory -Path "Themes/Light" -Force

# Create placeholder files
New-Item -ItemType File -Path "Themes/BaseTheme.axaml" -Force
New-Item -ItemType File -Path "Themes/Dark/DeepOcean.axaml" -Force
New-Item -ItemType File -Path "Themes/Dark/ForestNight.axaml" -Force
New-Item -ItemType File -Path "Themes/Dark/CrimsonDark.axaml" -Force
New-Item -ItemType File -Path "Themes/Dark/PurpleHaze.axaml" -Force
New-Item -ItemType File -Path "Themes/Dark/ClassicDark.axaml" -Force
New-Item -ItemType File -Path "Themes/Light/LightModern.axaml" -Force
New-Item -ItemType File -Path "Themes/Light/HighContrast.axaml" -Force

Write-Host "Theme folder structure created successfully!"
```

### Bash Script (Linux/macOS)

```bash
#!/bin/bash

# Navigate to project root
cd src/MakeItOffline

# Create theme folder structure
mkdir -p Themes/Dark
mkdir -p Themes/Light

# Create placeholder files
touch Themes/BaseTheme.axaml
touch Themes/Dark/DeepOcean.axaml
touch Themes/Dark/ForestNight.axaml
touch Themes/Dark/CrimsonDark.axaml
touch Themes/Dark/PurpleHaze.axaml
touch Themes/Dark/ClassicDark.axaml
touch Themes/Light/LightModern.axaml
touch Themes/Light/HighContrast.axaml

echo "Theme folder structure created successfully!"
```

---

## 12. Common Issues and Solutions

### Issue: Theme doesn't update immediately

**Solution**: Ensure you're using `DynamicResource`, not `StaticResource`

```xml
<!-- Wrong -->
<Button Background="{StaticResource AccentPrimaryBrush}"/>

<!-- Correct -->
<Button Background="{DynamicResource AccentPrimaryBrush}"/>
```

### Issue: Theme resource not found

**Solution**: Check that BaseTheme.axaml is merged in theme file

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceInclude Source="../BaseTheme.axaml"/>
</ResourceDictionary.MergedDictionaries>
```

### Issue: Application crashes on theme switch

**Solution**: Verify all resource keys exist in BaseTheme.axaml

---

## Next Steps

1. Create the folder structure using the provided scripts
2. Copy BaseTheme.axaml content to your project
3. Create all 7 theme files with color overrides
4. Implement ThemeService.cs
5. Update App.axaml.cs to initialize ThemeService
6. Migrate existing hardcoded colors to dynamic resources
7. Add theme selector UI to settings
8. Test all themes thoroughly
9. Add theme persistence to settings

---

**Implementation Time Estimate**: 6-8 hours
**Testing Time Estimate**: 2-4 hours
**Documentation Time Estimate**: 1-2 hours
**Total**: 9-14 hours

**Status**: Ready for Implementation
