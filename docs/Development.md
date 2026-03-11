# Development Guide

## Prerequisites

- Windows 10/11 (WPF requires Windows)
- .NET 8 SDK
- Visual Studio 2022 / JetBrains Rider
- Git

## Setup Development Environment

1. Clone the repository:
```bash
git clone https://github.com/your-username/skipro_ai.git
cd skipro_ai
```

2. Restore NuGet packages:
```bash
dotnet restore SkiproAI.sln
```

3. Build the solution:
```bash
dotnet build SkiproAI.sln
```

4. Run the application:
```bash
dotnet run --project src/SkiproAI.App/SkiproAI.App.csproj
```

## Project Structure Guidelines

### Adding New Features

1. **UI Feature**:
   - Add View in `src/SkiproAI.App/Views/`
   - Add ViewModel in `src/SkiproAI.App/ViewModels/`
   - Register ViewModel in `App.xaml.cs` ConfigureServices
   - Add styles in `src/SkiproAI.App/Assets/Styles/`

2. **Business Logic**:
   - Define interface in `src/SkiproAI.Core/Abstractions/`
   - Implement service in `src/SkiproAI.Core/Services/`
   - Register service in `Core/Abstractions/ServiceCollectionExtensions.cs`

3. **External Integration**:
   - Implement in `src/SkiproAI.Infrastructure/`
   - Register in `Infrastructure/Configuration/ServiceCollectionExtensions.cs`

4. **Background/Heavy Operation**:
   - Implement in `src/SkiproAI.ChildProcess/Services/`
   - Add IPC interface in `ChildProcess/Ipc/`
   - Update IpcService with new methods

## Coding Standards

### General Rules
- Use C# 12 features
- Enable nullable reference types
- Follow [.NET Design Guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/)
- Use meaningful names, avoid abbreviations unless widely accepted

### Naming Conventions
- **Classes, Methods, Properties**: PascalCase
- **Private Fields**: _camelCase
- **Interfaces**: IPascalCase
- **Constants**: PascalCase
- **Local Variables**: camelCase
- **Parameters**: camelCase

### File Organization
- One class per file
- File name matches class name
- Organize files by feature, not by type
- Keep files small and focused (prefer < 500 lines)

## Testing Guidelines

### Unit Tests
- Write unit tests for all core logic
- Use xUnit framework
- Follow AAA pattern (Arrange, Act, Assert)
- Test naming convention: `MethodName_Condition_ExpectedResult`

### Example Test:
```csharp
[Fact]
public void Add_WhenTwoNumbersProvided_ReturnsSum()
{
    // Arrange
    var calculator = new Calculator();
    
    // Act
    var result = calculator.Add(2, 3);
    
    // Assert
    Assert.Equal(5, result);
}
```

## Git Workflow

### Branch Naming
- Feature branches: `feature/description-of-feature`
- Bugfix branches: `bugfix/description-of-fix`
- Release branches: `release/version-number`
- Hotfix branches: `hotfix/description-of-fix`

### Commit Messages
Follow conventional commits format:
```
<type>(<scope>): <description>

[optional body]
```

Types:
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Formatting, missing semi colons, etc; no code change
- `refactor`: Refactoring production code
- `test`: Adding tests, refactoring test; no production code change
- `chore`: Updating build tasks, package manager configs, etc; no production code change

Example:
```
feat(ui): add dark mode support

- Add dark mode theme resources
- Add theme toggle button in settings
- Persist theme preference in user config
```

## Debugging Tips

### Debugging Child Process
1. In Visual Studio: Debug → Attach to Process
2. Select `SkiproAI.ChildProcess.exe`
3. Set breakpoints in child process code

### IPC Debugging
- Enable debug logging for IPC operations
- Use tools like Pipe Monitor to inspect pipe traffic
- Check event logs for connection issues

### Common Issues
1. **Build errors related to WPF targets**: Ensure you're building on Windows
2. **Child process not starting**: Check path configuration and permissions
3. **IPC connection failures**: Verify pipe name matches and no other process is using it

## Release Process

1. Update version number in all project files
2. Run full test suite
3. Create release tag
4. Build release version:
```bash
dotnet publish -c Release -r win-x64 --self-contained true
```
5. Create installer package
6. Draft release notes
7. Publish to GitHub releases
