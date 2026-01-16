# Suggested Commands for Make-It-Offline Development

## Build Commands
```bash
# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Build in Release mode
dotnet build -c Release
```

## Testing Commands
```bash
# Run all tests
dotnet test

# Run tests with coverage
dotnet test /p:CollectCoverage=true

# Run specific test project
dotnet test tests/MakeItOffline.Tests/MakeItOffline.Tests.csproj
dotnet test tests/MakeItOffline.UI.Tests/MakeItOffline.UI.Tests.csproj
```

## Running the Application
```bash
# Run from root
dotnet run --project src/MakeItOffline/MakeItOffline.Avalonia.csproj

# Run with hot reload (development)
dotnet watch --project src/MakeItOffline/MakeItOffline.Avalonia.csproj
```

## EF Core Database Commands
```bash
# Add new migration
dotnet ef migrations add MigrationName --project src/MakeItOffline

# Update database
dotnet ef database update --project src/MakeItOffline

# Generate SQL script
dotnet ef migrations script --project src/MakeItOffline
```

## Git Commands (Windows)
```bash
# Check status
git status

# View recent commits
git log --oneline -10

# Stage changes
git add .

# Commit (use heredoc format from CLAUDE.md)
git commit -m "message"
```

## Windows System Commands
Note: Project runs on Windows, use PowerShell or Git Bash equivalents:
- `dir` or `ls` for listing files
- `type` or `cat` for viewing files
- `findstr` or `grep` for searching
