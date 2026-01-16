# Code Style and Conventions

## Naming Conventions
- **Classes/Interfaces**: PascalCase (e.g., `DownloadService`, `IVideoRepository`)
- **Methods**: PascalCase (e.g., `AddDownloadAsync`)
- **Properties**: PascalCase (e.g., `DownloadPath`)
- **Private fields**: _camelCase (e.g., `_settingsService`)
- **Local variables**: camelCase (e.g., `videoItem`)
- **Constants**: PascalCase (e.g., `MaxConcurrentDownloads`)

## Architecture Patterns
- **MVVM**: Views bind to ViewModels via DataContext
- **Repository Pattern**: Data access through IXxxRepository interfaces
- **Dependency Injection**: Services injected through constructors
- **CommunityToolkit.Mvvm**: Use [ObservableProperty], [RelayCommand] attributes

## File Organization
- One class per file (except nested types)
- ViewModels end with `ViewModel`
- Services end with `Service`
- Repositories end with `Repository`
- Tests end with `Tests`

## XAML Conventions
- Views use `.axaml` extension (Avalonia)
- Code-behind in `.axaml.cs`
- Bindings use `{Binding PropertyName}`
- Commands use `{Binding CommandName}`

## Documentation
- XML documentation on public APIs
- CLAUDE.md for AI assistants
- README.md files in key directories

## Forbidden Practices
- ❌ TODO comments in committed code (create GitHub issues instead)
- ❌ Incomplete features in PRs
- ❌ Stub methods that don't work
- ❌ Code without tests (aim for 80%+ coverage)
