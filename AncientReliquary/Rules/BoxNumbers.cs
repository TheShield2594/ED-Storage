namespace AncientReliquary.Rules;

/// <summary>
/// The numbers admins use for the boxes. A box keeps its number until the server restarts, also when another box is picked up.
/// Otherwise "/reliquary empty 2" could empty a different box from the one just listed.
/// </summary>
public sealed class BoxNumbers<T> where T : struct
{
    private readonly List<T> _seen = [];

    /// <summary>The placed boxes with their numbers. New ones get the next free number.</summary>
    public List<(int Number, T Box)> Of(IReadOnlyList<T> placed)
    {
        _seen.AddRange(placed.Except(_seen));
        return [.. placed.Select(box => (_seen.IndexOf(box) + 1, box)).OrderBy(b => b.Item1)];
    }

    /// <summary>The box with this number, or null when it is not placed (any more). 0 means the only box there is.</summary>
    public T? Find(int number, IReadOnlyList<T> placed) =>
        number == 0 ? placed.Count == 1 ? placed[0] : null
        : Of(placed).Where(b => b.Number == number).Select(b => (T?)b.Box).FirstOrDefault();
}
