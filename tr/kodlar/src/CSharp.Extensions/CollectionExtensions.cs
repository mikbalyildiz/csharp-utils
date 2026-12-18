namespace CSharp.Extensions;

/// <summary>Diziler, listeler ve sözlükler için extension metotlar.</summary>
public static class CollectionExtensions
{
    /// <summary>Dizi null ise ya da hiç elemanı yoksa true.</summary>
    public static bool IsNullOrEmpty<T>(this IEnumerable<T>? source) =>
        source is null || !source.Any();

    /// <summary>Her eleman için, indeksiyle birlikte <paramref name="action"/> çalıştırır.</summary>
    public static void ForEach<T>(this IEnumerable<T> source, Action<T, int> action)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);

        var index = 0;
        foreach (var item in source)
            action(item, index++);
    }

    /// <summary>
    /// Sonuçların bir sayfasını döndürür. <paramref name="page"/>, kullanıcının
    /// gördüğü sayfa numaraları gibi 1'den başlar.
    /// </summary>
    public static IEnumerable<T> Paginate<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        return source.Skip((page - 1) * pageSize).Take(pageSize);
    }

    /// <summary>Elemanları rastgele sırada içeren yeni bir liste (Fisher–Yates).</summary>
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

    /// <summary>Boş olmayan bir listeden rastgele bir eleman.</summary>
    /// <exception cref="InvalidOperationException">Liste boş.</exception>
    public static T PickRandom<T>(this IReadOnlyList<T> source, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Count == 0)
            throw new InvalidOperationException("Cannot pick from an empty list.");

        return source[(random ?? Random.Shared).Next(source.Count)];
    }

    /// <summary>Her öğeyi yalnızca <see cref="List{T}"/> değil, herhangi bir <see cref="ICollection{T}"/> içine ekler.</summary>
    public static void AddRange<T>(this ICollection<T> target, IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
            target.Add(item);
    }

    /// <summary>Koşula uyan her elemanı siler ve kaç tanesinin silindiğini döndürür.</summary>
    public static int RemoveWhere<T>(this ICollection<T> target, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(predicate);

        var doomed = target.Where(predicate).ToList();
        foreach (var item in doomed)
            target.Remove(item);
        return doomed.Count;
    }

    /// <summary>Var olan değeri döndürür ya da <paramref name="factory"/> ile oluşturulan bir değer ekler.</summary>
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
    /// <paramref name="other"/> içindeki her kaydı sözlüğe kopyalar.
    /// <paramref name="overwrite"/> false değilse var olan anahtarların üzerine yazılır.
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

    /// <summary>Null değerleri ayıklar ve eleman tipini buna göre daraltır.</summary>
    public static IEnumerable<T> WhereNotNull<T>(this IEnumerable<T?> source) where T : class =>
        source.Where(item => item is not null)!;

    /// <summary>Koşula uyan ilk elemanın indeksi, yoksa -1.</summary>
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
    /// Elemanları <paramref name="separator"/> ile birleştirir.
    /// <paramref name="lastSeparator"/> verilirse son elemandan önce o kullanılır,
    /// böylece "elma, armut ve muz" gibi doğal listeler oluşur.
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
