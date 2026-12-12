using System;
using System.Collections.Generic;

namespace MakeItOffline.Avalonia.Models;

public sealed record SubscriptionCheckProfile(Guid Id, string Name, List<int> ChannelIds, List<int> PlaylistIds)
{
    public override string ToString() => Name;
}
