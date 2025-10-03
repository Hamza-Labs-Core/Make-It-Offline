# Contributing to Make It Offline

Thank you for considering contributing to Make It Offline! This document provides guidelines for contributing to the project.

## Getting Started

1. Fork the repository
2. Clone your fork: `git clone https://github.com/YOUR-USERNAME/Make-It-Offline.git`
3. Create a new branch: `git checkout -b feature/your-feature-name`
4. Make your changes
5. Build and test: `dotnet build && dotnet test`
6. Commit your changes: `git commit -m "Description of changes"`
7. Push to your fork: `git push origin feature/your-feature-name`
8. Open a Pull Request

## Development Setup

### Prerequisites

- .NET 9.0 SDK or later
- yt-dlp (for testing download functionality)
- A code editor (Visual Studio, VS Code, Rider, etc.)

### Building the Project

```bash
dotnet build
```

### Running Tests

```bash
dotnet test
```

### Running the Application

```bash
dotnet run --project src/MakeItOffline/MakeItOffline.csproj -- [command] [options]
```

## Code Style

- Follow standard C# coding conventions
- Use meaningful variable and method names
- Add XML documentation comments for public APIs
- Keep methods small and focused
- Write unit tests for new functionality

## Pull Request Guidelines

- Provide a clear description of the changes
- Reference any related issues
- Ensure all tests pass
- Update documentation if needed
- Keep PRs focused on a single feature or fix

## Reporting Issues

When reporting issues, please include:

- A clear description of the problem
- Steps to reproduce
- Expected vs actual behavior
- Your environment (OS, .NET version, etc.)
- Relevant logs or error messages

## Feature Requests

We welcome feature requests! Please:

- Check existing issues first to avoid duplicates
- Provide a clear use case
- Describe the expected behavior
- Consider if the feature aligns with the project's goals

## Code of Conduct

- Be respectful and inclusive
- Focus on constructive feedback
- Help create a welcoming environment for all contributors

## Questions?

Feel free to open an issue for questions or discussion!
