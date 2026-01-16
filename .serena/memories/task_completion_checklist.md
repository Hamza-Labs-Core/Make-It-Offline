# Task Completion Checklist

## Before Marking a Task as Complete

### 1. Build Verification
```bash
dotnet build
```
- ✅ Build must succeed with 0 errors
- ⚠️ Address any new warnings

### 2. Test Execution
```bash
dotnet test
```
- ✅ All tests must pass
- ✅ New functionality must have tests (80%+ coverage target)

### 3. Code Quality
- ✅ No TODO comments (implement or create GitHub issue)
- ✅ Follows naming conventions
- ✅ Appropriate logging added
- ✅ Error handling in place

### 4. Documentation
- ✅ Update relevant .md files for architectural changes
- ✅ XML documentation on public APIs
- ✅ Update CHANGELOG.md for significant changes

### 5. Manual Verification
- ✅ Feature works in running application
- ✅ No regressions in existing functionality

## Definition of Done Summary
1. All tests pass
2. Build succeeds
3. Code is tested (80%+ coverage)
4. Logging is in place
5. Documentation updated
6. No warnings
7. Manually verified
8. No TODO comments

## TDD Workflow
1. Write failing test (Red)
2. Write minimal code to pass (Green)
3. Refactor while keeping tests green
