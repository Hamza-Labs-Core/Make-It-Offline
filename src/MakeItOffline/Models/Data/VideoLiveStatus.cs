namespace MakeItOffline.Avalonia.Models.Data;

/// <summary>
/// Whether a video is a livestream, and where it is in its life. Stored as a number; existing videos read as
/// <see cref="NotLive"/>.
/// </summary>
public enum VideoLiveStatus
{
    /// <summary>An ordinary video, or a stream nobody watches any more.</summary>
    NotLive = 0,

    /// <summary>A scheduled stream or premiere that has not started.</summary>
    Upcoming = 1,

    /// <summary>Live right now.</summary>
    Live = 2,

    /// <summary>A stream that has ended; the finished video can be downloaded.</summary>
    WasLive = 3,

    /// <summary>Ended, but the site is still processing the finished video. Counts as finished.</summary>
    PostLive = 4
}

/// <summary>
/// What became of recording a livestream.
/// </summary>
public enum LiveRecordingState
{
    /// <summary>Never recorded.</summary>
    None = 0,

    /// <summary>Being recorded, or waiting for the stream to start.</summary>
    Recording = 1,

    /// <summary>Recorded until the stream ended.</summary>
    Complete = 2,

    /// <summary>Stopped, cancelled or failed before the stream ended.</summary>
    Interrupted = 3
}
