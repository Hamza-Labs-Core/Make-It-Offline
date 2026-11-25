using System;

namespace MakeItOffline.Tests.Helpers;

/// <summary>
/// Reports at once, so that tests see every report. Progress&lt;T&gt; reports some time later.
/// </summary>
internal sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
{
    public void Report(T value) => handler(value);
}
