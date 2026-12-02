using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Services;

/// <summary>
/// "Stop checking a channel after N videos already in the library in a row": the newest videos come first, so a
/// run of videos the library already has means the rest are old. Counted for each of the channel's addresses on
/// its own; a new video starts the count again. A limit of 0 reads every entry.
/// </summary>
public sealed class KnownVideoLimit
{
    private readonly int _limit;
    private readonly IReadOnlyList<int> _addressStarts;
    private int _address = -1;
    private int _inARow;
    private bool _addressStopped;

    /// <param name="limit">How many known videos in a row stop an address; 0 or less never stops.</param>
    /// <param name="addressStarts">The index of the first entry of each address, in order; empty for one address.</param>
    public KnownVideoLimit(int limit, IReadOnlyList<int>? addressStarts = null)
    {
        _limit = Math.Max(0, limit);
        _addressStarts = addressStarts ?? Array.Empty<int>();
    }

    /// <summary>The limit; 0 when it is off.</summary>
    public int Limit => _limit;

    /// <summary>Whether reading stopped early at one or more addresses.</summary>
    public bool StoppedEarly { get; private set; }

    /// <summary>
    /// Whether the entry at <paramref name="index"/> is read. False once its address reached the limit.
    /// Call it for every entry, in order.
    /// </summary>
    public bool ShouldRead(int index)
    {
        var address = AddressOf(index);
        if (address != _address)
        {
            _address = address;
            _inARow = 0;
            _addressStopped = false;
        }

        return !_addressStopped;
    }

    /// <summary>The entry just read is already in the library.</summary>
    /// <returns>True when this one reached the limit: the rest of this address is not read.</returns>
    public bool Known()
    {
        if (_limit == 0)
            return false;

        _inARow++;
        if (_inARow < _limit)
            return false;

        _addressStopped = true;
        StoppedEarly = true;
        return true;
    }

    /// <summary>The entry just read is new: the count starts again.</summary>
    public void New() => _inARow = 0;

    /// <summary>What the check's output says when it stopped early.</summary>
    public string StoppedMessage => $"Stopped after {_limit} known videos in a row (setting)";

    private int AddressOf(int index)
    {
        var address = 0;
        for (var i = 1; i < _addressStarts.Count; i++)
        {
            if (index >= _addressStarts[i])
                address = i;
        }

        return address;
    }
}
