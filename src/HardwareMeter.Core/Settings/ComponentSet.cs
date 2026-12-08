using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;
using HardwareMeter.Core.Monitoring;

namespace HardwareMeter.Core.Settings;

/// <summary>
/// A set of Components, kept in catalogue order and equal to any other set of the same Components, so settings
/// that hold one still compare by value. Saved as a list of Component names, such as <c>["Cpu", "Gpu"]</c>.
/// </summary>
[JsonConverter(typeof(ComponentSetJsonConverter))]
public sealed class ComponentSet : IEquatable<ComponentSet>, IReadOnlyCollection<Component>
{
    private readonly Component[] _components;

    public ComponentSet(IEnumerable<Component> components)
    {
        _components = components.Distinct().Order().ToArray();
        foreach (var component in _components)
        {
            if (!Enum.IsDefined(component))
                throw new ArgumentOutOfRangeException(nameof(components), component, "Not a Component.");
        }
    }

    public static ComponentSet Empty { get; } = new([]);

    /// <summary>Every Component.</summary>
    public static ComponentSet All { get; } = new(Enum.GetValues<Component>());

    public int Count => _components.Length;

    public bool Contains(Component component) => _components.Contains(component);

    /// <summary>This set with <paramref name="component"/> added when <paramref name="included"/>, or removed when not.</summary>
    public ComponentSet With(Component component, bool included) =>
        Contains(component) == included
            ? this
            : new ComponentSet(included ? _components.Append(component) : _components.Where(c => c != component));

    public bool Equals(ComponentSet? other) => other is not null && _components.SequenceEqual(other._components);

    public override bool Equals(object? obj) => Equals(obj as ComponentSet);

    public override int GetHashCode() => _components.Aggregate(0, (hash, c) => hash | (1 << (int)c));

    public static bool operator ==(ComponentSet? left, ComponentSet? right) => Equals(left, right);

    public static bool operator !=(ComponentSet? left, ComponentSet? right) => !Equals(left, right);

    public IEnumerator<Component> GetEnumerator() => ((IEnumerable<Component>)_components).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Reads and writes a <see cref="ComponentSet"/> as a list of Components, with the caller's enum options.</summary>
internal sealed class ComponentSetJsonConverter : JsonConverter<ComponentSet>
{
    public override ComponentSet Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var components = JsonSerializer.Deserialize<Component[]>(ref reader, options)
            ?? throw new JsonException("A set of Components can't be null.");
        if (components.Any(c => !Enum.IsDefined(c)))
            throw new JsonException("Not a Component.");
        return new ComponentSet(components);
    }

    public override void Write(Utf8JsonWriter writer, ComponentSet value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.ToArray(), options);
}
