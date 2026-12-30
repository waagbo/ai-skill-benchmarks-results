namespace TaskBoard.Shared.Contracts;

/// <summary>
/// A list that equals another holding equal items in the same order, so that a record holding one, such as
/// <see cref="CardDto"/>, still compares by what it holds.
/// </summary>
public sealed class ValueList<T> : List<T>, IEquatable<ValueList<T>>
{
    public ValueList()
    {
    }

    public ValueList(IEnumerable<T> items)
        : base(items)
    {
    }

    public bool Equals(ValueList<T>? other) => other is not null && this.SequenceEqual(other);

    public override bool Equals(object? obj) => Equals(obj as ValueList<T>);

    public override int GetHashCode() => Count;
}
