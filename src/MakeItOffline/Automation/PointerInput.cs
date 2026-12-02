using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// Moves and presses a mouse of its own inside a window, through the same path as the real mouse. The real mouse stays where it is.
/// </summary>
public static class PointerInput
{
    private const int DragSteps = 8;

    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(20);
    private static readonly ConditionalWeakTable<TopLevel, MouseDevice> Mice = new();

    public static void Hover(Visual target)
    {
        var (root, center) = GetCenter(target);
        Send(root, RawPointerEventType.Move, center);
    }

    /// <summary>
    /// Take the mouse out of the window, so that nothing is hovered any more.
    /// </summary>
    public static void Leave(TopLevel root) => Send(root, RawPointerEventType.LeaveWindow, new Point(-1, -1));

    public static void Click(Visual target)
    {
        var (root, center) = GetCenter(target);
        Click(root, center);
    }

    public static void DoubleClick(Visual target)
    {
        var (root, center) = GetCenter(target);
        Click(root, center);
        Click(root, center);
    }

    public static async Task DragAsync(Visual target, double x, double y)
    {
        var (root, start) = GetCenter(target);
        Send(root, RawPointerEventType.Move, start);
        Send(root, RawPointerEventType.LeftButtonDown, start, RawInputModifiers.LeftMouseButton);

        var position = start;
        for (var step = 1; step <= DragSteps; step++)
        {
            position = start + new Vector(x * step / DragSteps, y * step / DragSteps);
            Send(root, RawPointerEventType.Move, position, RawInputModifiers.LeftMouseButton);
            await Task.Delay(StepDelay);
        }

        Send(root, RawPointerEventType.LeftButtonUp, position);
    }

    /// <summary>
    /// Press the mouse on <paramref name="source"/>, move it onto <paramref name="target"/> step by step and let go there.
    /// For a tree item, its own line is the target, not the items inside it. The target is found after the press, as a
    /// person aims after it: pressing can move things (choosing a library folder shows "All Videos" above the tree).
    /// </summary>
    public static async Task DragToAsync(Visual source, Visual target)
    {
        var (root, start) = GetCenter(HeaderOf(source));
        Send(root, RawPointerEventType.Move, start);
        Send(root, RawPointerEventType.LeftButtonDown, start, RawInputModifiers.LeftMouseButton);
        await Task.Delay(StepDelay);
        Dispatcher.UIThread.RunJobs();
        var (_, end) = GetCenter(HeaderOf(target));

        for (var step = 1; step <= DragSteps; step++)
        {
            var position = start + (end - start) * step / DragSteps;
            Send(root, RawPointerEventType.Move, position, RawInputModifiers.LeftMouseButton);
            await Task.Delay(StepDelay);
        }

        Send(root, RawPointerEventType.LeftButtonUp, end);
    }

    private static Visual HeaderOf(Visual target) =>
        target is TreeViewItem
            ? target.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "PART_HeaderPresenter") ?? target
            : target;

    private static void Click(TopLevel root, Point position)
    {
        Send(root, RawPointerEventType.Move, position);
        Send(root, RawPointerEventType.LeftButtonDown, position, RawInputModifiers.LeftMouseButton);
        Send(root, RawPointerEventType.LeftButtonUp, position);
    }

    private static void Send(TopLevel root, RawPointerEventType type, Point position, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        var mouse = Mice.GetValue(root, _ => new MouseDevice());
        root.PlatformImpl?.Input?.Invoke(
            new RawPointerEventArgs(mouse, (ulong)Environment.TickCount64, root, type, position, modifiers));
    }

    private static (TopLevel Root, Point Center) GetCenter(Visual target)
    {
        var root = TopLevel.GetTopLevel(target) ?? throw new AutomationException("It is not on the screen");
        var center = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), root)
            ?? throw new AutomationException("It is not on the screen");
        return (root, center);
    }
}
