using System.Globalization;
using System.Text.Json;
using PKForge.Domain;
using PKForge.Infrastructure;

namespace PKForge.App;

/// <summary>
/// The settings, in one JSON file replaced whole at each change. Each value keeps its type, as Android's do:
/// that is what a data archive carries from one device to another.
/// </summary>
internal sealed class DesktopPreferences : IPreferences
{
    private sealed record Kept(string Type, string Value);

    public static DesktopPreferences Only { get; } = new(Path.Combine(DesktopPaths.Data, "settings.json"));

    private readonly Lock _gate = new();
    private readonly string _path;
    private readonly Dictionary<string, Kept> _values;

    internal DesktopPreferences(string path)
    {
        _path = path;
        _values = Read(path);
    }

    private static Dictionary<string, Kept> Read(string path)
    {
        try
        {
            if (File.Exists(path)) return JsonSerializer.Deserialize<Dictionary<string, Kept>>(File.ReadAllBytes(path)) ?? [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException) { AtomicFile.KeepDamaged(path); }
        return [];
    }

    private void Write() => AtomicFile.Write(_path, JsonSerializer.SerializeToUtf8Bytes(new SortedDictionary<string, Kept>(_values, StringComparer.Ordinal), Pretty));

    private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

    // MAUI's shared names keep a store apart; PKForge uses none.
    private static string Name(string key, string? shared) => shared is null ? key : shared + "/" + key;

    public bool ContainsKey(string key, string? sharedName = null) { lock (_gate) return _values.ContainsKey(Name(key, sharedName)); }

    public void Remove(string key, string? sharedName = null) { lock (_gate) if (_values.Remove(Name(key, sharedName))) Write(); }

    public void Clear(string? sharedName = null)
    {
        lock (_gate)
        {
            if (sharedName is null) _values.Clear();
            else foreach (var key in _values.Keys.Where(k => k.StartsWith(sharedName + "/", StringComparison.Ordinal)).ToList()) _values.Remove(key);
            Write();
        }
    }

    public void Set<T>(string key, T value, string? sharedName = null)
    {
        if (value is null) { Remove(key, sharedName); return; }
        var kept = value switch
        {
            string text => new Kept("string", text),
            bool on => new Kept("bool", on ? "true" : "false"),
            int number => new Kept("int", number.ToString(CultureInfo.InvariantCulture)),
            long number => new Kept("long", number.ToString(CultureInfo.InvariantCulture)),
            float number => new Kept("float", number.ToString("R", CultureInfo.InvariantCulture)),
            double number => new Kept("double", number.ToString("R", CultureInfo.InvariantCulture)),
            DateTime moment => new Kept("long", moment.ToBinary().ToString(CultureInfo.InvariantCulture)),
            _ => throw new NotSupportedException($"A setting can't be a {typeof(T).Name}."),
        };
        lock (_gate)
        {
            var name = Name(key, sharedName);
            if (_values.TryGetValue(name, out var before) && before == kept) return;
            _values[name] = kept;
            Write();
        }
    }

    public T Get<T>(string key, T defaultValue, string? sharedName = null)
    {
        Kept? kept;
        lock (_gate) if (!_values.TryGetValue(Name(key, sharedName), out kept)) return defaultValue;
        try
        {
            var type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            object value = type == typeof(string) ? kept.Value
                : type == typeof(bool) ? kept.Value == "true"
                : type == typeof(DateTime) ? DateTime.FromBinary(long.Parse(kept.Value, CultureInfo.InvariantCulture))
                : Convert.ChangeType(kept.Value, type, CultureInfo.InvariantCulture);
            return (T)value;
        }
        catch (Exception error) when (error is FormatException or OverflowException or InvalidCastException) { return defaultValue; }
    }

    /// <summary>Everything a data archive can carry.</summary>
    public IReadOnlyList<PreferenceValue> All
    {
        get
        {
            lock (_gate)
                return [.. _values.Where(v => v.Value.Type != "double").OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => new PreferenceValue(v.Key, v.Value.Type, v.Value.Value))];
        }
    }

    /// <summary>Takes an archive's settings, all at once.</summary>
    public void Apply(IEnumerable<PreferenceValue> values)
    {
        lock (_gate)
        {
            foreach (var value in values) _values[value.Key] = new(value.Type, value.Value);
            Write();
        }
    }
}
