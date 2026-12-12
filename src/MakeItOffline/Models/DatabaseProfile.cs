using System;

namespace MakeItOffline.Avalonia.Models;

public sealed record DatabaseProfile(string Id, string Name, string DatabasePath,
    DateTime CreatedAtUtc, DateTime LastUsedAtUtc);
