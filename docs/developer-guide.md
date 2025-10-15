# Make-It-Offline Developer Guide

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Project Structure](#project-structure)
3. [Development Setup](#development-setup)
4. [Building & Running](#building--running)
5. [Testing Strategy](#testing-strategy)
6. [Code Style & Standards](#code-style--standards)
7. [Adding New Features](#adding-new-features)
8. [Database Management](#database-management)
9. [Debugging & Profiling](#debugging--profiling)
10. [Contributing Guidelines](#contributing-guidelines)

---

## Architecture Overview

Make-It-Offline is built using a modern, layered architecture with clear separation of concerns:

```mermaid
graph TD
    A[Presentation Layer - Avalonia UI] --> B[ViewModels - MVVM]
    B --> C[Service Layer]
    C --> D[Repository Layer]
    D --> E[Data Access - EF Core]
    E --> F[SQLite Database]

    C --> G[External Services]
    G --> H[yt-dlp]
    G --> I[FFmpeg]

    J[Dependency Injection] --> B
    J --> C
    J --> D
```

### Technology Stack

- **Framework**: .NET 9.0 with C# 13
- **UI Framework**: Avalonia 11.3.6 (Cross-platform XAML)
- **Architecture Pattern**: MVVM (Model-View-ViewModel)
- **Database**: SQLite with Entity Framework Core 9
- **Search**: SQLite FTS5 (Full-Text Search)
- **Download Engine**: YoutubeDLSharp (yt-dlp wrapper)
- **Media Processing**: FFMpegCore
- **Logging**: Serilog with multiple sinks
- **Testing**: xUnit, FluentAssertions, Moq
- **DI Container**: Microsoft.Extensions.DependencyInjection

### Design Principles

1. **SOLID Principles**: Single Responsibility, Open/Closed, Liskov Substitution, Interface Segregation, Dependency Inversion
2. **Clean Architecture**: Business logic independent of UI and data access
3. **Domain-Driven Design**: Rich domain models with business logic
4. **Test-Driven Development**: Write tests first, then implementation
5. **Async/Await Throughout**: Non-blocking operations for better performance

---

## Project Structure

```
Make-It-Offline/
├── src/
│   └── MakeItOffline/                    # Main application project
│       ├── App.axaml                     # Application resources and styles
│       ├── App.axaml.cs                  # Application entry point
│       ├── Program.cs                    # Main method and Serilog setup
│       │
│       ├── Models/                       # Domain models and entities
│       │   ├── Data/                     # Entity models (Video, Channel, etc.)
│       │   ├── Search/                   # Search-related models
│       │   ├── AppSettings.cs           # Application settings
│       │   └── DownloadItem.cs          # Download queue item
│       │
│       ├── ViewModels/                   # MVVM ViewModels
│       │   ├── MainWindowViewModel.cs   # Main window logic
│       │   ├── QueueViewModel.cs        # Download queue management
│       │   ├── SearchViewModel.cs       # Search functionality
│       │   └── ViewModelBase.cs         # Base class for all ViewModels
│       │
│       ├── Views/                        # Avalonia XAML views
│       │   ├── MainWindow.axaml         # Main application window
│       │   ├── QueueView.axaml          # Download queue UI
│       │   ├── SearchView.axaml         # Search interface
│       │   └── SettingsWindow.axaml     # Settings dialog
│       │
│       ├── Services/                     # Business logic services
│       │   ├── Search/                   # Search service implementation
│       │   │   ├── ISearchService.cs
│       │   │   ├── SearchService.cs
│       │   │   └── SearchQueryParser.cs
│       │   ├── DownloadService.cs       # Core download functionality
│       │   ├── DownloadQueueManager.cs  # Queue management
│       │   ├── SubscriptionService.cs   # Channel/playlist subscriptions
│       │   └── ProfilesService.cs       # Download profiles
│       │
│       ├── Data/                         # Data access layer
│       │   ├── MakeItOfflineDbContext.cs # Entity Framework context
│       │   ├── Repositories/            # Repository pattern implementations
│       │   └── Configurations/          # Entity configurations
│       │
│       ├── Common/                       # Shared utilities
│       │   ├── Result.cs                # Result pattern for error handling
│       │   ├── RetryPolicy.cs           # Retry logic
│       │   └── Extensions/              # Extension methods
│       │
│       ├── Converters/                   # XAML value converters
│       ├── Exceptions/                   # Custom exception types
│       └── Migrations/                   # EF Core database migrations
│
├── tests/
│   └── MakeItOffline.Tests/             # Test project
│       ├── Services/                     # Service layer tests
│       ├── Models/                       # Model tests
│       ├── ViewModels/                   # ViewModel tests
│       └── Integration/                  # Integration tests
│
├── docs/                                  # Documentation
├── design/                                # UI/UX design files (Penpot)
├── .github/                              # GitHub Actions workflows
└── MakeItOffline.sln                     # Solution file
```

---

## Development Setup

### Prerequisites

1. **Development Tools**
   - [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
   - IDE: Visual Studio 2022, VS Code, or JetBrains Rider
   - Git for version control

2. **External Dependencies**
   - [yt-dlp](https://github.com/yt-dlp/yt-dlp/releases) - Download engine
   - [FFmpeg](https://ffmpeg.org/download.html) - Media processing (optional)

3. **Development Dependencies**
   ```bash
   # Install global tools
   dotnet tool install --global dotnet-ef
   dotnet tool install --global dotnet-format
   dotnet tool install --global coverlet.console
   ```

### Environment Setup

1. **Clone Repository**
   ```bash
   git clone https://github.com/meywd/Make-It-Offline.git
   cd Make-It-Offline
   ```

2. **Restore Dependencies**
   ```bash
   dotnet restore
   ```

3. **Initialize Database**
   ```bash
   cd src/MakeItOffline
   dotnet ef database update
   ```

4. **Configure Settings**
   - Copy `docs/appsettings.example.json` to `%APPDATA%/Make-It-Offline/appsettings.json`
   - Update paths for yt-dlp and FFmpeg

---

## Building & Running

### Development Build

```bash
# Build in Debug mode
dotnet build

# Run with hot reload
dotnet watch --project src/MakeItOffline/MakeItOffline.Avalonia.csproj

# Run with specific log level
MAKEITOFFLINE_LOG_LEVEL=Debug dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

### Release Build

```bash
# Build for release
dotnet build -c Release

# Publish self-contained for Windows
dotnet publish -c Release -r win-x64 --self-contained

# Publish for Linux
dotnet publish -c Release -r linux-x64 --self-contained

# Publish for macOS
dotnet publish -c Release -r osx-x64 --self-contained
```

### Running Tests

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover

# Run specific test category
dotnet test --filter Category=Unit
dotnet test --filter Category=Integration

# Run tests in parallel
dotnet test --parallel
```

---

## Testing Strategy

### Test Categories

1. **Unit Tests** (200+ tests)
   - Service layer logic
   - Model validation
   - Utility functions
   - ViewModels

2. **Integration Tests** (80+ tests)
   - Database operations
   - Service interactions
   - Repository patterns
   - End-to-end workflows

3. **UI Tests** (48+ tests)
   - View rendering
   - User interactions
   - Data binding
   - Performance

### Writing Tests

#### Unit Test Example

```csharp
[Fact]
public async Task DownloadService_AddDownload_ValidUrl_Succeeds()
{
    // Arrange
    var mockQueue = new Mock<IDownloadQueueManager>();
    var service = new DownloadService(mockQueue.Object);
    var url = "https://youtube.com/watch?v=test";

    // Act
    var result = await service.AddDownloadAsync(url, new DownloadOptions());

    // Assert
    Assert.NotNull(result);
    Assert.Equal(DownloadStatus.Queued, result.Status);
    mockQueue.Verify(q => q.AddToQueueAsync(It.IsAny<DownloadItem>()), Times.Once);
}
```

#### Integration Test Example

```csharp
[Fact]
public async Task SearchService_Search_ReturnsResultsFromDatabase()
{
    // Arrange
    using var context = CreateInMemoryContext();
    await SeedTestData(context);
    var service = new SearchService(context, CreateLogger());

    // Act
    var results = await service.SearchAsync("test query");

    // Assert
    Assert.NotEmpty(results);
    Assert.All(results, r => Assert.Contains("test", r.Video.Title.ToLower()));
}
```

### Test Coverage Requirements

- **Target**: 80%+ overall coverage
- **Current**: 85%+ coverage achieved
- **Critical Paths**: 100% coverage required for:
  - Download management
  - Queue operations
  - Payment processing (if applicable)
  - Data persistence

---

## Code Style & Standards

### C# Coding Conventions

```csharp
// File organization
using System;                          // System namespaces first
using System.Collections.Generic;
using System.Threading.Tasks;

using Avalonia.Controls;               // Third-party namespaces

using MakeItOffline.Models;            // Project namespaces
using MakeItOffline.Services;

namespace MakeItOffline.ViewModels;    // File-scoped namespace

// Class structure
public class ExampleService : IExampleService
{
    // Private fields
    private readonly ILogger<ExampleService> _logger;
    private readonly IRepository _repository;

    // Constructor
    public ExampleService(ILogger<ExampleService> logger, IRepository repository)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    // Public methods
    public async Task<Result<Data>> GetDataAsync(int id)
    {
        try
        {
            var data = await _repository.GetByIdAsync(id);
            return Result<Data>.Success(data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get data for ID: {Id}", id);
            return Result<Data>.Failure($"Failed to retrieve data: {ex.Message}");
        }
    }

    // Private methods
    private bool ValidateData(Data data)
    {
        return data != null && !string.IsNullOrWhiteSpace(data.Name);
    }
}
```

### XAML Style Guide

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MakeItOffline.Views.ExampleView">

    <!-- Resources at top -->
    <UserControl.Resources>
        <SolidColorBrush x:Key="PrimaryBrush" Color="#007ACC"/>
    </UserControl.Resources>

    <!-- Main content -->
    <Grid RowDefinitions="Auto,*,Auto">

        <!-- Header -->
        <TextBlock Grid.Row="0"
                   Text="Title"
                   Classes="h1"/>

        <!-- Content -->
        <ScrollViewer Grid.Row="1">
            <StackPanel Spacing="10">
                <!-- Content here -->
            </StackPanel>
        </ScrollViewer>

        <!-- Footer -->
        <Border Grid.Row="2"
                Classes="footer">
            <TextBlock Text="Status"/>
        </Border>

    </Grid>

</UserControl>
```

### Naming Conventions

| Element | Convention | Example |
|---------|------------|---------|
| **Classes** | PascalCase | `DownloadService` |
| **Interfaces** | IPascalCase | `IDownloadService` |
| **Methods** | PascalCase | `GetDownloadAsync()` |
| **Properties** | PascalCase | `IsDownloading` |
| **Private Fields** | _camelCase | `_downloadQueue` |
| **Parameters** | camelCase | `downloadItem` |
| **Constants** | UPPER_CASE | `MAX_RETRIES` |
| **Events** | PascalCase | `DownloadCompleted` |

---

## Adding New Features

### Feature Development Workflow

1. **Create Feature Branch**
   ```bash
   git checkout -b feature/new-feature-name
   ```

2. **Write Tests First (TDD)**
   ```csharp
   [Fact]
   public async Task NewFeature_Should_Work()
   {
       // Write failing test
   }
   ```

3. **Implement Feature**
   - Add models if needed
   - Create/update services
   - Add ViewModels
   - Create Views

4. **Update Database (if needed)**
   ```bash
   dotnet ef migrations add AddNewFeature
   dotnet ef database update
   ```

5. **Run Tests**
   ```bash
   dotnet test
   ```

6. **Update Documentation**
   - Add XML documentation comments
   - Update relevant .md files

7. **Create Pull Request**
   - Ensure all tests pass
   - Add description and screenshots
   - Reference related issues

### Example: Adding a New Service

1. **Define Interface** (`Services/INewService.cs`)
   ```csharp
   public interface INewService
   {
       Task<Result<Data>> ProcessAsync(Input input);
   }
   ```

2. **Implement Service** (`Services/NewService.cs`)
   ```csharp
   public class NewService : INewService
   {
       private readonly ILogger<NewService> _logger;

       public NewService(ILogger<NewService> logger)
       {
           _logger = logger;
       }

       public async Task<Result<Data>> ProcessAsync(Input input)
       {
           // Implementation
       }
   }
   ```

3. **Register in DI** (`Program.cs`)
   ```csharp
   services.AddScoped<INewService, NewService>();
   ```

4. **Write Tests** (`Tests/Services/NewServiceTests.cs`)
   ```csharp
   public class NewServiceTests
   {
       [Fact]
       public async Task ProcessAsync_ValidInput_ReturnsSuccess()
       {
           // Test implementation
       }
   }
   ```

---

## Database Management

### Entity Framework Core

#### Creating a New Entity

1. **Define Entity Model** (`Models/Data/NewEntity.cs`)
   ```csharp
   public class NewEntity
   {
       public int Id { get; set; }
       public required string Name { get; set; }
       public DateTime CreatedAt { get; set; }

       // Navigation properties
       public ICollection<RelatedEntity> RelatedEntities { get; set; }
   }
   ```

2. **Add to DbContext** (`Data/MakeItOfflineDbContext.cs`)
   ```csharp
   public DbSet<NewEntity> NewEntities { get; set; }
   ```

3. **Configure Entity** (`Data/Configurations/NewEntityConfiguration.cs`)
   ```csharp
   public class NewEntityConfiguration : IEntityTypeConfiguration<NewEntity>
   {
       public void Configure(EntityTypeBuilder<NewEntity> builder)
       {
           builder.HasKey(e => e.Id);
           builder.Property(e => e.Name).IsRequired().HasMaxLength(255);
           builder.HasIndex(e => e.Name);
       }
   }
   ```

4. **Create Migration**
   ```bash
   dotnet ef migrations add AddNewEntity
   dotnet ef database update
   ```

### Database Operations Best Practices

```csharp
// Use async operations
var entity = await context.Entities.FirstOrDefaultAsync(e => e.Id == id);

// Use projections for read-only queries
var dto = await context.Entities
    .Where(e => e.IsActive)
    .Select(e => new EntityDto
    {
        Id = e.Id,
        Name = e.Name
    })
    .ToListAsync();

// Use transactions for multiple operations
using var transaction = await context.Database.BeginTransactionAsync();
try
{
    await context.AddAsync(entity1);
    await context.AddAsync(entity2);
    await context.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
```

---

## Debugging & Profiling

### Debugging Tips

1. **Enable Detailed Logging**
   ```csharp
   // Set in appsettings.json or environment variable
   "Serilog": {
     "MinimumLevel": "Debug"
   }
   ```

2. **Use Conditional Breakpoints**
   ```csharp
   // Right-click breakpoint → Conditions
   // Example: item.Priority == DownloadPriority.High
   ```

3. **Debug Async Code**
   ```csharp
   // Use ConfigureAwait(false) carefully
   await SomeAsyncMethod().ConfigureAwait(false);

   // Check synchronization context
   Debug.Assert(SynchronizationContext.Current == null);
   ```

### Performance Profiling

1. **Memory Profiling**
   ```csharp
   // Track memory allocations
   var before = GC.GetTotalMemory(false);
   // ... operation ...
   var after = GC.GetTotalMemory(false);
   _logger.LogDebug("Memory used: {Bytes} bytes", after - before);
   ```

2. **Timing Operations**
   ```csharp
   using var activity = Activity.StartActivity("OperationName");
   try
   {
       // ... operation ...
   }
   finally
   {
       _logger.LogDebug("Operation took {Duration}ms",
           activity?.Duration.TotalMilliseconds);
   }
   ```

3. **SQL Query Analysis**
   ```csharp
   // Enable EF Core query logging
   optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information)
       .EnableSensitiveDataLogging()
       .EnableDetailedErrors();
   ```

---

## Contributing Guidelines

### Pull Request Process

1. **Fork and Clone**
   ```bash
   git clone https://github.com/yourusername/Make-It-Offline.git
   ```

2. **Create Feature Branch**
   ```bash
   git checkout -b feature/amazing-feature
   ```

3. **Make Changes**
   - Follow coding standards
   - Write/update tests
   - Update documentation

4. **Commit with Conventional Commits**
   ```bash
   git commit -m "feat: add amazing feature"
   git commit -m "fix: resolve issue with downloads"
   git commit -m "docs: update API documentation"
   ```

5. **Push and Create PR**
   ```bash
   git push origin feature/amazing-feature
   ```

### Commit Message Format

```
<type>(<scope>): <subject>

<body>

<footer>
```

**Types:**
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Code style changes
- `refactor`: Code refactoring
- `test`: Test additions/changes
- `chore`: Build/tooling changes

**Example:**
```
feat(search): implement fuzzy search algorithm

- Add Levenshtein distance calculation
- Support typo tolerance up to 2 characters
- Update search service tests

Closes #123
```

### Code Review Checklist

- [ ] Code follows project style guidelines
- [ ] Tests are included and passing
- [ ] Documentation is updated
- [ ] No TODO comments in code
- [ ] Build succeeds without warnings
- [ ] Performance impact considered
- [ ] Security implications reviewed
- [ ] Breaking changes documented

---

## Useful Resources

### Documentation
- [Avalonia Documentation](https://docs.avaloniaui.net/)
- [Entity Framework Core](https://docs.microsoft.com/ef/core/)
- [xUnit Testing](https://xunit.net/docs/getting-started/netcore/cmdline)
- [Serilog](https://serilog.net/)

### Tools
- [Avalonia UI Designer](https://github.com/AvaloniaUI/Avalonia)
- [DB Browser for SQLite](https://sqlitebrowser.org/)
- [Penpot](https://penpot.app/) - UI/UX Design

### Community
- [GitHub Discussions](https://github.com/meywd/Make-It-Offline/discussions)
- [Discord Server](https://discord.gg/makeitoffline) (planned)
- [Stack Overflow](https://stackoverflow.com/questions/tagged/makeitoffline)

---

*Last updated: October 2024 | Version 0.2.0-beta*