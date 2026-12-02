using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MakeItOffline.Avalonia.Models.Search;

/// <summary>
/// How a saved search keeps the whole Library filter in <see cref="SavedSearch.FiltersJson"/>:
/// <c>{"Version":2,"Filter":{...}}</c>. Rows saved by older versions hold the old search screen's filter
/// (<see cref="SearchFilter"/>) or only a query, and still load.
/// </summary>
public static class SavedLibrarySearch
{
    /// <summary>The format written now.</summary>
    public const int CurrentVersion = 2;

    private static readonly JsonSerializerOptions Options = new()
    {
        IgnoreReadOnlyProperties = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Envelope(int Version, LibraryFilter? Filter);

    /// <summary>A saved search for <paramref name="filter"/>.</summary>
    public static SavedSearch Create(string name, LibraryFilter filter) => new()
    {
        Name = name,
        Query = filter.SearchText ?? string.Empty,
        FiltersJson = Serialize(filter)
    };

    public static string Serialize(LibraryFilter filter) =>
        JsonSerializer.Serialize(new Envelope(CurrentVersion, filter), Options);

    /// <summary>The Library filter a saved search stands for, whatever version saved it. Never fails.</summary>
    public static LibraryFilter ToFilter(SavedSearch search)
    {
        var query = string.IsNullOrWhiteSpace(search.Query) ? null : search.Query;
        if (string.IsNullOrWhiteSpace(search.FiltersJson))
        {
            return new LibraryFilter { SearchText = query };
        }

        try
        {
            using var document = JsonDocument.Parse(search.FiltersJson);
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("Version", out var version)
                && version.ValueKind == JsonValueKind.Number)
            {
                return JsonSerializer.Deserialize<Envelope>(search.FiltersJson, Options)?.Filter ?? new LibraryFilter { SearchText = query };
            }

            var old = JsonSerializer.Deserialize<SearchFilter>(search.FiltersJson);
            return old == null ? new LibraryFilter { SearchText = query } : FromOldFilter(old, query);
        }
        catch (JsonException)
        {
            return new LibraryFilter { SearchText = query };
        }
    }

    /// <summary>The filter of the old search screen: lengths in seconds, sizes in bytes, tags separated by commas.</summary>
    private static LibraryFilter FromOldFilter(SearchFilter old, string? query)
    {
        var text = string.IsNullOrWhiteSpace(old.Query) ? query : old.Query;
        var tags = (old.Tags ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => $"tag:\"{t.Replace("\"", string.Empty)}\"");
        var searchText = string.Join(" ", new[] { text }.Concat(tags).Where(t => !string.IsNullOrWhiteSpace(t)));

        return new LibraryFilter
        {
            SearchText = searchText.Length == 0 ? null : searchText,
            Status = old.Status is { } status && Enum.TryParse<Data.DownloadStatus>(status.ToString(), out var dataStatus) ? dataStatus : null,
            ChannelId = old.ChannelId,
            Uploader = old.Uploader,
            MinDurationSeconds = old.MinDuration,
            MaxDurationSeconds = old.MaxDuration,
            MinFileSizeBytes = old.MinFileSize,
            MaxFileSizeBytes = old.MaxFileSize,
            DownloadedAfter = old.DownloadedAfter,
            DownloadedBefore = old.DownloadedBefore,
            UploadedAfter = old.UploadedAfter,
            UploadedBefore = old.UploadedBefore,
            Quality = old.Quality,
            Format = old.Format
        };
    }
}
