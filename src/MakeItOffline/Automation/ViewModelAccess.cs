using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using MakeItOffline.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace MakeItOffline.Avalonia.Automation;

/// <summary>
/// Reaches features that have no control on any screen, such as scheduled downloads.
/// </summary>
public sealed class ViewModelAccess
{
    private const string Suffix = "ViewModel";

    private readonly IServiceProvider _services;
    private readonly Func<IReadOnlyList<Window>> _getWindows;
    private readonly Dictionary<Type, object> _created = new();

    public ViewModelAccess(IServiceProvider services, Func<IReadOnlyList<Window>> getWindows)
    {
        _services = services;
        _getWindows = getWindows;
    }

    public static IReadOnlyList<Type> Types { get; } = typeof(ViewModelBase).Assembly.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith(Suffix, StringComparison.Ordinal))
        .OrderBy(t => t.Name)
        .ToList();

    public static string GetName(Type type) => type.Name[..^Suffix.Length];

    public static IEnumerable<PropertyInfo> GetCommands(Type type)
    {
        return type.GetProperties().Where(p => typeof(ICommand).IsAssignableFrom(p.PropertyType)).OrderBy(p => p.Name);
    }

    public static IEnumerable<PropertyInfo> GetValues(Type type)
    {
        return type.GetProperties()
            .Where(p => p.GetIndexParameters().Length == 0 && !typeof(ICommand).IsAssignableFrom(p.PropertyType))
            .OrderBy(p => p.Name);
    }

    public bool IsLive(Type type) => FindLive(type) != null;

    /// <summary>
    /// The instance a window is using now, or else one that is kept for the command line.
    /// </summary>
    public object Resolve(string name)
    {
        var type = Types.FirstOrDefault(t => string.Equals(GetName(t), name, StringComparison.OrdinalIgnoreCase)
                                          || string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new AutomationException($"There is no view model '{name}'. Use 'vm list'.");

        if (FindLive(type) is { } live)
        {
            return live;
        }

        if (_created.TryGetValue(type, out var existing))
        {
            return existing;
        }

        try
        {
            var instance = ActivatorUtilities.CreateInstance(_services, type);
            _created[type] = instance;
            return instance;
        }
        catch (InvalidOperationException ex)
        {
            throw new AutomationException($"{GetName(type)} is only available while its screen is open ({ex.Message})");
        }
    }

    public ICommand GetCommand(object viewModel, string name)
    {
        var property = GetCommands(viewModel.GetType())
            .FirstOrDefault(p => Same(p.Name, name) || Same(p.Name, name + "Command"))
            ?? throw new AutomationException(
                $"It has no command '{name}'. Commands: {string.Join(", ", GetCommands(viewModel.GetType()).Select(p => p.Name[..^"Command".Length]))}");
        return (ICommand)property.GetValue(viewModel)!;
    }

    public object? Get(object viewModel, string path)
    {
        object? current = viewModel;
        foreach (var name in path.Split('.'))
        {
            if (current == null)
            {
                return null;
            }

            current = GetProperty(current, name).GetValue(current);
        }

        return current;
    }

    public void Set(object viewModel, string path, string value)
    {
        var split = path.LastIndexOf('.');
        var owner = split < 0 ? viewModel : Get(viewModel, path[..split])
            ?? throw new AutomationException($"{path[..split]} is empty");
        var property = GetProperty(owner, path[(split + 1)..]);

        if (property.SetMethod?.IsPublic != true)
        {
            throw new AutomationException($"{property.Name} cannot be changed");
        }

        property.SetValue(owner, Convert(viewModel, property.PropertyType, value));
    }

    /// <summary>
    /// Turn what was typed into what a command expects. Entities are looked up by ID in the lists of the view model.
    /// </summary>
    public object? ConvertParameter(object viewModel, ICommand command, string? value)
    {
        if (value == null)
        {
            return null;
        }

        var generic = command.GetType().GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRelayCommand<>));
        return generic == null ? value : Convert(viewModel, generic.GetGenericArguments()[0], value);
    }

    /// <summary>
    /// A value as text. Lists show their entries.
    /// </summary>
    public static string Format(object? value)
    {
        return value switch
        {
            null => "(none)",
            string text => text,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            IDictionary dictionary => string.Join(Environment.NewLine, dictionary.Keys.Cast<object>().Select(k => $"{k} = {dictionary[k]}")),
            IEnumerable list => FormatList(list),
            _ => FormatObject(value)
        };
    }

    private static string FormatList(IEnumerable list)
    {
        var lines = list.Cast<object?>().Select((item, i) => $"{i + 1}. {FormatObject(item)}").ToList();
        return lines.Count == 0 ? "(empty)" : string.Join(Environment.NewLine, lines);
    }

    private static string FormatObject(object? item)
    {
        if (item == null)
        {
            return "(none)";
        }

        var text = ElementFinder.GetItemText(item);
        var id = GetId(item);
        return id == null ? text : $"{text} (id {id})";
    }

    private static object? GetId(object item)
    {
        var type = item.GetType();
        return (type.GetProperty("Id") ?? type.GetProperty("QueueId"))?.GetValue(item);
    }

    private object? Convert(object viewModel, Type target, string value)
    {
        var type = Nullable.GetUnderlyingType(target) ?? target;

        if (type == typeof(string) || type == typeof(object))
        {
            return value;
        }

        if (value is "null" or "(none)" && (Nullable.GetUnderlyingType(target) != null || !target.IsValueType))
        {
            return null;
        }

        var converter = TypeDescriptor.GetConverter(type);
        if (converter.CanConvertFrom(typeof(string)))
        {
            try
            {
                return converter.ConvertFromInvariantString(value);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException)
            {
                var choices = type.IsEnum ? $" Choices: {string.Join(", ", Enum.GetNames(type))}" : string.Empty;
                throw new AutomationException($"'{value}' is not a {type.Name}.{choices}");
            }
        }

        return FindEntity(viewModel, type, value)
            ?? throw new AutomationException($"No {type.Name} with ID or name '{value}' is loaded");
    }

    private static object? FindEntity(object viewModel, Type type, string value)
    {
        var loaded = GetValues(viewModel.GetType())
            .Where(p => typeof(IEnumerable).IsAssignableFrom(p.PropertyType) && p.PropertyType != typeof(string))
            .Select(p => p.GetValue(viewModel))
            .OfType<IEnumerable>()
            .SelectMany(l => l.Cast<object?>())
            .Where(type.IsInstanceOfType)
            .Cast<object>()
            .ToList();

        return loaded.FirstOrDefault(i => Same(GetId(i)?.ToString() ?? string.Empty, value))
            ?? loaded.FirstOrDefault(i => Same(ElementFinder.GetItemText(i), value));
    }

    private object? FindLive(Type type)
    {
        foreach (var window in _getWindows().Reverse())
        {
            var found = window.GetSelfAndVisualDescendants().OfType<Control>()
                .Select(c => c.DataContext)
                .FirstOrDefault(d => d?.GetType() == type);
            if (found != null)
            {
                return found;
            }
        }

        // Pages that are not shown at the moment belong to the main view model
        foreach (var window in _getWindows())
        {
            if (window.DataContext is not MainWindowViewModel main)
            {
                continue;
            }

            var child = typeof(MainWindowViewModel)
                .GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                .Where(f => f.FieldType == type)
                .Select(f => f.GetValue(main))
                .FirstOrDefault(v => v != null);
            if (child != null)
            {
                return child;
            }
        }

        return null;
    }

    private static PropertyInfo GetProperty(object owner, string name)
    {
        return owner.GetType().GetProperties().FirstOrDefault(p => Same(p.Name, name))
            ?? throw new AutomationException(
                $"{owner.GetType().Name} has no '{name}'. It has: {string.Join(", ", GetValues(owner.GetType()).Select(p => p.Name))}");
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
