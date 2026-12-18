namespace CSharp.Extensions;

/// <summary>Extension methods for sequences, lists and dictionaries.</summary>
public static class CollectionExtensions
{
    /// <summary>True when the sequence is null or has no elements.</summary>
    public static bool IsNullOrEmpty<T>(this IEnumerable<T>? source) =>
        source is null || !source.Any();

    /// <summary>Runs <paramref name="action"/> for each element, with its index.</summary>
    public static void ForEach<T>(this IEnumerable<T> source, Action<T, int> action)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        var index = 0;
        foreach (var item in source)
            action(item, index++);
    }

    /// <summary>
    /// Returns one page of results. <paramref name="page"/> starts at 1, like
    /// the page numbers a user sees.
    /// </summary>
    public static IEnumerable<T> Paginate<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        return source.Skip((page - 1) * pageSize).Take(pageSize);
    }

    /// <summary>A new list with the elements in random order (Fisher–Yates).</summary>
    public static List<T> Shuffle<T>(this IEnumerable<T> source, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        random ??= Random.Shared;
        var list = source.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    /// <summary>A random element of a non-empty list.</summary>
    /// <exception cref="InvalidOperationException">The list is empty.</exception>
    public static T PickRandom<T>(this IReadOnlyList<T> source, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Count == 0)
            throw new InvalidOperationException("Cannot pick from an empty list.");

        return source[(random ?? Random.Shared).Next(source.Count)];
    }

    /// <summary>Adds every item to any <see cref="ICollection{T}"/>, not only <see cref="List{T}"/>.</summary>
    public static void AddRange<T>(this ICollection<T> target, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
            target.Add(item);
    }

    /// <summary>Removes every element that matches and returns how many were removed.</summary>
    public static int RemoveWhere<T>(this ICollection<T> target, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(predicate);

        var doomed = target.Where(predicate).ToList();
        foreach (var item in doomed)
            target.Remove(item);
        return doomed.Count;
    }

    /// <summary>Returns the existing value or adds one created by <paramref name="factory"/>.</summary>
    public static TValue GetOrAdd<TKey, TValue>(this IDictionary<TKey, TValue> dictionary,
        TKey key, Func<TKey, TValue> factory)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(factory);

        if (!dictionary.TryGetValue(key, out var value))
        {
            value = factory(key);
            dictionary[key] = value;
        }
        return value;
    }

    /// <summary>
    /// Copies every entry of <paramref name="other"/> into the dictionary.
    /// Existing keys are overwritten unless <paramref name="overwrite"/> is false.
    /// </summary>
    public static void Merge<TKey, TValue>(this IDictionary<TKey, TValue> dictionary,
        IEnumerable<KeyValuePair<TKey, TValue>> other, bool overwrite = true)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(other);

        foreach (var (key, value) in other)
        {
            if (overwrite || !dictionary.ContainsKey(key))
                dictionary[key] = value;
        }
    }

    /// <summary>Filters out nulls and narrows the element type accordingly.</summary>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source) where T : class =>
        source.Where(item => item is not null)!;

    /// <summary>Index of the first element that matches, or -1.</summary>
    public static int IndexOf<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        var index = 0;
        foreach (var item in source)
        {
            if (predicate(item))
                return index;
            index++;
        }
        return -1;
    }

    /// <summary>
    /// Joins the elements with <paramref name="separator"/>. When
    /// <paramref name="lastSeparator"/> is given it is used before the last
    /// element, for natural lists such as "elma, armut ve muz".
    /// </summary>
    public static string JoinToString<T>(this IEnumerable<T> source, string separator = ", ",
        string? lastSeparator = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var items = source.Select(x => x?.ToString() ?? string.Empty).ToList();
        if (lastSeparator is null || items.Count < 2)
            return string.Join(separator, items);

        return string.Join(separator, items.Take(items.Count - 1)) + lastSeparator + items[^1];
    }
}
