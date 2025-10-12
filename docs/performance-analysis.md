# Performance Analysis - Database Queries

## Analysis Date
2025-10-11

## Current Database Schema

The application uses SQLite with the following tables:
- Videos (primary entity)
- Channels
- Playlists
- Tags
- PlaylistVideos (join table)
- ChannelPlaylists (join table)
- DownloadHistories

## Current Indexes

Based on `MakeItOfflineDbContext.cs`:

### Video Table
- Primary Key: Id
- Indexes:
  - Url
  - Status
  - DownloadedAt
  - ChannelId

### Channel Table
- Primary Key: Id
- Indexes:
  - Url
  - ChannelId
  - IsSubscribed

### Playlist Table
- Primary Key: Id
- Indexes:
  - Url
  - PlaylistId
  - IsSubscribed

## Common Query Patterns

From `VideoRepository.cs` analysis:

### 1. Paged Video List (GetPagedAsync)
```csharp
query = _context.Videos
    .Include(v => v.Channel)
    .Include(v => v.Tags)
    .Where(v => v.Status == statusFilter)  // Optional
    .OrderBy/OrderByDescending(v => sortBy)
    .Skip(skip)
    .Take(take)
```

**Frequency**: Very high (every page load)
**Current Performance**: Not measured yet
**Optimization Needed**: Composite indexes for Status+SortColumn

### 2. Search Queries (SearchPagedAsync)
```csharp
query = _context.Videos
    .Include(v => v.Channel)
    .Include(v => v.Tags)
    .Where(v => v.Status == statusFilter)  // Optional
    .Where(v => v.Title.ToLower().Contains(query) || 
                v.Description.ToLower().Contains(query) ||
                v.Uploader.ToLower().Contains(query))
    .OrderBy/OrderByDescending(v => sortBy)
    .Skip(skip)
    .Take(take)
```

**Frequency**: High (user searches)
**Current Performance**: Not measured yet
**Optimization Needed**: FTS (Full-Text Search) or trigram indexes

### 3. Count Queries (GetTotalCountAsync, GetSearchCountAsync)
```csharp
query = _context.Videos
    .Where(v => v.Status == statusFilter)  // Optional
    .Count()
```

**Frequency**: High (every page load, pagination)
**Current Performance**: Not measured yet
**Optimization Needed**: Query result caching

## Identified Performance Issues

### Issue 1: Missing Composite Indexes
Current indexes are single-column, but queries often filter by Status and sort by another column.

**Impact**: Full table scans for sorted queries with status filter
**Solution**: Add composite indexes

### Issue 2: No Query Tracking Optimization
All queries use Entity Framework tracking, even for read-only operations.

**Impact**: Unnecessary memory overhead and change tracking
**Solution**: Add `.AsNoTracking()` to read queries

### Issue 3: No Query Result Caching
Count queries and frequently accessed data are recalculated on every request.

**Impact**: Redundant database queries
**Solution**: Implement IMemoryCache for counts and recent queries

### Issue 4: Eager Loading All Relations
Every query includes Channel and Tags, even when not needed.

**Impact**: Larger data transfers, more memory
**Solution**: Selective includes based on use case

## Recommended Composite Indexes

Based on common query patterns:

1. **Status + CreatedAt** (for default sorting)
2. **Status + DownloadedAt** (for date downloaded sorting)
3. **Status + Title** (for title sorting with filter)
4. **ChannelId + CreatedAt** (for channel video lists)
5. **Uploader + CreatedAt** (for uploader grouping)

## Expected Performance Improvements

### With Composite Indexes
- Query time: **50-70% reduction** for filtered+sorted queries
- Scalability: Linear performance up to 100k+ records

### With AsNoTracking
- Memory usage: **30-50% reduction** for large result sets
- Query execution: **10-20% faster** (no change tracking overhead)

### With Caching
- Count queries: **99% reduction** (instant from cache)
- Repeat queries: **90% reduction** (5-minute cache TTL)

### Combined Impact
- Estimated **5-10x performance improvement** for typical queries
- Memory usage **reduced by 40-60%**
- Startup time **< 2 seconds** even with 100k videos

## Benchmarking Plan

### Test Scenarios
1. **Baseline**: 1k, 10k, 100k video records
2. **Query Types**: GetPaged, SearchPaged, GetTotalCount
3. **Metrics**: Execution time, memory usage, CPU usage

### Acceptance Criteria
- GetPagedAsync: < 100ms for any dataset size
- SearchPagedAsync: < 100ms for any dataset size
- GetTotalCountAsync: < 50ms (or instant from cache)
- Memory overhead: < 500MB for 100k videos

## Next Steps

1. ✅ Document current state (this file)
2. ⏳ Add composite indexes to MakeItOfflineDbContext
3. ⏳ Optimize VideoRepository with AsNoTracking
4. ⏳ Implement VideoCacheService
5. ⏳ Write benchmark tests
6. ⏳ Profile with dotTrace/ANTS Performance Profiler

## References

- [EF Core Performance Best Practices](https://learn.microsoft.com/en-us/ef/core/performance/)
- [SQLite Query Optimization](https://www.sqlite.org/optoverview.html)
- [Avalonia Virtualization](https://docs.avaloniaui.net/)
