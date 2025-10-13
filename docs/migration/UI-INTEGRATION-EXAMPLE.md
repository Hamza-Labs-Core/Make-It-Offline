# Tartube Import UI Integration Example

This document shows how to integrate the `TartubeImportCoordinator` into the UI.

## Overview

The `TartubeImportCoordinator` handles all the complexity:
- ✅ Detects file type (pickle vs JSON) automatically
- ✅ Converts pickle to JSON using Python script
- ✅ Validates the data
- ✅ Imports with progress reporting
- ✅ Cleans up temporary files

**The UI just needs to:**
1. Let user select a file (tartube.db or JSON)
2. Show progress
3. Display results

## ViewModel Example

```csharp
// ViewModels/Import/TartubeImportViewModel.cs
using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.Services.Import;

namespace MakeItOffline.Avalonia.ViewModels.Import;

public partial class TartubeImportViewModel : ObservableObject
{
    private readonly TartubeImportCoordinator _coordinator;

    [ObservableProperty]
    private string? _selectedFilePath;

    [ObservableProperty]
    private string? _tartubeDownloadsPath;

    [ObservableProperty]
    private bool _isImporting;

    [ObservableProperty]
    private string _progressMessage = "";

    [ObservableProperty]
    private double _progressPercentage;

    [ObservableProperty]
    private ImportStatistics? _previewStats;

    [ObservableProperty]
    private ImportStatistics? _importResults;

    [ObservableProperty]
    private bool _skipDuplicates = true;

    [ObservableProperty]
    private bool _markChannelsAsSubscribed = true;

    public TartubeImportViewModel(TartubeImportCoordinator coordinator)
    {
        _coordinator = coordinator;
    }

    [RelayCommand]
    private async Task SelectFileAsync()
    {
        // Use Avalonia file picker
        var dialog = new OpenFileDialog
        {
            Title = "Select Tartube Database",
            Filters = new List<FileDialogFilter>
            {
                new() { Name = "Tartube Database", Extensions = { "db", "json" } },
                new() { Name = "All Files", Extensions = { "*" } }
            }
        };

        var result = await dialog.ShowAsync(/* parent window */);
        if (result != null && result.Length > 0)
        {
            SelectedFilePath = result[0];
            await LoadPreviewAsync();
        }
    }

    [RelayCommand]
    private void AutoDetect()
    {
        var detectedPath = _coordinator.AutoDetectTartubeDatabase();
        if (detectedPath != null)
        {
            SelectedFilePath = detectedPath;
            await LoadPreviewAsync();
        }
        else
        {
            // Show message: "No Tartube database found in common locations"
        }
    }

    private async Task LoadPreviewAsync()
    {
        if (string.IsNullOrEmpty(SelectedFilePath))
            return;

        IsImporting = true;
        ProgressMessage = "Loading preview...";

        try
        {
            var options = CreateImportOptions();
            var result = await _coordinator.GetPreviewAsync(SelectedFilePath, options);

            if (result.Success)
            {
                PreviewStats = result.Data;
            }
            else
            {
                // Show error message
                ProgressMessage = $"Error: {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            ProgressMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsImporting = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanImport))]
    private async Task ImportAsync()
    {
        if (string.IsNullOrEmpty(SelectedFilePath))
            return;

        IsImporting = true;
        ProgressMessage = "Starting import...";
        ProgressPercentage = 0;

        try
        {
            var options = CreateImportOptions();
            var progress = new Progress<ImportProgress>(p =>
            {
                ProgressMessage = p.Message ?? GetPhaseMessage(p.Phase);
                ProgressPercentage = p.PercentComplete;
            });

            var result = await _coordinator.ImportFromTartubeAsync(
                SelectedFilePath,
                options,
                progress
            );

            if (result.Success)
            {
                ImportResults = result.Data;
                ProgressMessage = "Import complete!";
                ProgressPercentage = 100;
            }
            else
            {
                ProgressMessage = $"Import failed: {result.ErrorMessage}";
            }
        }
        catch (Exception ex)
        {
            ProgressMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsImporting = false;
        }
    }

    private bool CanImport() => !string.IsNullOrEmpty(SelectedFilePath) && !IsImporting;

    private ImportOptions CreateImportOptions()
    {
        return new ImportOptions
        {
            TartubeDownloadsPath = TartubeDownloadsPath,
            SkipDuplicates = SkipDuplicates,
            MarkChannelsAsSubscribed = MarkChannelsAsSubscribed,
            ImportVideos = true,
            ImportPlaylists = true
        };
    }

    private string GetPhaseMessage(ImportPhase phase)
    {
        return phase switch
        {
            ImportPhase.Loading => "Loading data...",
            ImportPhase.Validating => "Validating...",
            ImportPhase.ImportingChannels => "Importing channels...",
            ImportPhase.ImportingPlaylists => "Importing playlists...",
            ImportPhase.ImportingVideos => "Importing videos...",
            ImportPhase.Complete => "Complete!",
            _ => "Processing..."
        };
    }
}
```

## View Example (AXAML)

```xml
<!-- Views/Import/TartubeImportView.axaml -->
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:MakeItOffline.Avalonia.ViewModels.Import"
             x:Class="MakeItOffline.Avalonia.Views.Import.TartubeImportView"
             x:DataType="vm:TartubeImportViewModel">

    <StackPanel Spacing="20" Margin="20">

        <!-- File Selection -->
        <Border BorderBrush="{DynamicResource SystemAccentColor}"
                BorderThickness="1"
                CornerRadius="8"
                Padding="20">
            <StackPanel Spacing="15">
                <TextBlock Text="Select Tartube Database"
                          FontSize="18"
                          FontWeight="Bold"/>

                <StackPanel Orientation="Horizontal" Spacing="10">
                    <TextBox Text="{Binding SelectedFilePath}"
                            IsReadOnly="True"
                            Width="400"/>
                    <Button Content="Browse..."
                           Command="{Binding SelectFileCommand}"/>
                    <Button Content="Auto-Detect"
                           Command="{Binding AutoDetectCommand}"/>
                </StackPanel>

                <TextBlock Text="Select tartube.db or tartube_export.json"
                          Foreground="Gray"
                          FontSize="12"/>
            </StackPanel>
        </Border>

        <!-- Preview Statistics -->
        <Border BorderBrush="{DynamicResource SystemAccentColor}"
                BorderThickness="1"
                CornerRadius="8"
                Padding="20"
                IsVisible="{Binding PreviewStats, Converter={x:Static ObjectConverters.IsNotNull}}">
            <StackPanel Spacing="10">
                <TextBlock Text="Import Preview"
                          FontSize="18"
                          FontWeight="Bold"/>

                <StackPanel Spacing="5">
                    <TextBlock>
                        <Run Text="📺 Videos: "/>
                        <Run Text="{Binding PreviewStats.TotalVideos}" FontWeight="Bold"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="📁 Channels: "/>
                        <Run Text="{Binding PreviewStats.TotalChannels}" FontWeight="Bold"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="📋 Playlists: "/>
                        <Run Text="{Binding PreviewStats.TotalPlaylists}" FontWeight="Bold"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="💾 Files found: "/>
                        <Run Text="{Binding PreviewStats.FilesFound}" FontWeight="Bold"/>
                        <Run Text=" ("/>
                        <Run Text="{Binding PreviewStats.FilesMissing}"/>
                        <Run Text=" missing)"/>
                    </TextBlock>
                </StackPanel>
            </StackPanel>
        </Border>

        <!-- Import Options -->
        <Border BorderBrush="{DynamicResource SystemAccentColor}"
                BorderThickness="1"
                CornerRadius="8"
                Padding="20"
                IsVisible="{Binding PreviewStats, Converter={x:Static ObjectConverters.IsNotNull}}">
            <StackPanel Spacing="10">
                <TextBlock Text="Import Options"
                          FontSize="18"
                          FontWeight="Bold"/>

                <CheckBox Content="Skip duplicate videos"
                         IsChecked="{Binding SkipDuplicates}"/>
                <CheckBox Content="Mark all channels as subscribed"
                         IsChecked="{Binding MarkChannelsAsSubscribed}"/>

                <TextBlock Text="Tartube Downloads Folder (optional):"
                          Margin="0,10,0,0"/>
                <StackPanel Orientation="Horizontal" Spacing="10">
                    <TextBox Text="{Binding TartubeDownloadsPath}"
                            Width="400"/>
                    <Button Content="Browse..."/>
                </StackPanel>
                <TextBlock Text="Needed to locate downloaded video files"
                          Foreground="Gray"
                          FontSize="12"/>
            </StackPanel>
        </Border>

        <!-- Progress -->
        <Border BorderBrush="{DynamicResource SystemAccentColor}"
                BorderThickness="1"
                CornerRadius="8"
                Padding="20"
                IsVisible="{Binding IsImporting}">
            <StackPanel Spacing="10">
                <TextBlock Text="{Binding ProgressMessage}"
                          FontSize="16"/>
                <ProgressBar Value="{Binding ProgressPercentage}"
                            Maximum="100"
                            Height="20"/>
            </StackPanel>
        </Border>

        <!-- Import Results -->
        <Border BorderBrush="{DynamicResource SystemAccentColor}"
                BorderThickness="1"
                CornerRadius="8"
                Padding="20"
                IsVisible="{Binding ImportResults, Converter={x:Static ObjectConverters.IsNotNull}}">
            <StackPanel Spacing="10">
                <TextBlock Text="Import Complete! ✓"
                          FontSize="18"
                          FontWeight="Bold"
                          Foreground="Green"/>

                <TextBlock Text="Successfully imported:"/>
                <StackPanel Spacing="5" Margin="20,0,0,0">
                    <TextBlock>
                        <Run Text="✓ "/>
                        <Run Text="{Binding ImportResults.ImportedChannels}"/>
                        <Run Text=" channels"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="✓ "/>
                        <Run Text="{Binding ImportResults.ImportedPlaylists}"/>
                        <Run Text=" playlists"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="✓ "/>
                        <Run Text="{Binding ImportResults.ImportedVideos}"/>
                        <Run Text=" videos"/>
                    </TextBlock>
                    <TextBlock>
                        <Run Text="💾 "/>
                        <Run Text="{Binding ImportResults.FilesFound}"/>
                        <Run Text=" video files found"/>
                    </TextBlock>
                </StackPanel>

                <TextBlock Text="Skipped:"
                          Margin="0,10,0,0"
                          IsVisible="{Binding ImportResults.SkippedVideos, Converter={x:Static MathConverters.IsGreaterThanZero}}"/>
                <StackPanel Spacing="5" Margin="20,0,0,0"
                           IsVisible="{Binding ImportResults.SkippedVideos, Converter={x:Static MathConverters.IsGreaterThanZero}}">
                    <TextBlock>
                        <Run Text="⊘ "/>
                        <Run Text="{Binding ImportResults.SkippedVideos}"/>
                        <Run Text=" duplicate videos (already in library)"/>
                    </TextBlock>
                </StackPanel>
            </StackPanel>
        </Border>

        <!-- Action Buttons -->
        <StackPanel Orientation="Horizontal"
                   Spacing="10"
                   HorizontalAlignment="Right">
            <Button Content="Cancel"
                   IsVisible="{Binding !IsImporting}"/>
            <Button Content="Import"
                   Command="{Binding ImportCommand}"
                   IsVisible="{Binding !IsImporting}"
                   IsEnabled="{Binding CanImport}"/>
            <Button Content="Done"
                   IsVisible="{Binding ImportResults, Converter={x:Static ObjectConverters.IsNotNull}}"/>
        </StackPanel>

    </StackPanel>
</UserControl>
```

## Dependency Injection Setup

```csharp
// Program.cs or App.axaml.cs
services.AddSingleton<TartubeImportCoordinator>();
services.AddTransient<TartubeImportViewModel>();
```

## Usage Summary

**From the user's perspective:**

1. Click "Import from Tartube"
2. Select `tartube.db` file (or click Auto-Detect)
3. Preview shows statistics
4. Click "Import"
5. Progress bar shows conversion + import
6. Done! See results

**The coordinator handles everything automatically:**
- Detects pickle vs JSON
- Converts pickle to JSON if needed
- Validates data
- Imports with progress
- Cleans up temp files

**No user intervention needed for the technical conversion process!**
