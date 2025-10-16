namespace MakeItOffline.Models.Translation;

/// <summary>
/// Cost estimate for a translation operation
/// </summary>
public class TranslationCostEstimate
{
    /// <summary>
    /// Total number of characters to translate
    /// </summary>
    public int TotalCharacters { get; set; }

    /// <summary>
    /// Number of characters available in cache
    /// </summary>
    public int CachedCharacters { get; set; }

    /// <summary>
    /// Number of characters that will be billed
    /// </summary>
    public int BillableCharacters { get; set; }

    /// <summary>
    /// Estimated cost in USD
    /// </summary>
    public decimal EstimatedCost { get; set; }

    /// <summary>
    /// Cost saved by using cache
    /// </summary>
    public decimal CacheSavings { get; set; }

    /// <summary>
    /// Cache hit rate (0-1)
    /// </summary>
    public double CacheHitRate => TotalCharacters > 0
        ? (double)CachedCharacters / TotalCharacters
        : 0;

    /// <summary>
    /// Cache hit rate as percentage
    /// </summary>
    public double CacheHitRatePercentage => CacheHitRate * 100;

    /// <summary>
    /// Number of subtitle files being estimated
    /// </summary>
    public int FileCount { get; set; } = 1;
}
