using CSharp.Extensions;

namespace CSharp.Extensions.Tests;

public class CollectionExtensionsTests
{
    [Fact]
    public void IsNullOrEmpty()
    {
        Assert.True(((int[]?)null).IsNullOrEmpty());
        Assert.True(Array.Empty<int>().IsNullOrEmpty());
        Assert.False(new[] { 1 }.IsNullOrEmpty());
    }

    [Fact]
    public void ForEach_passes_index()
    {
        var seen = new List<string>();
        new[] { "a", "b" }.ForEach((item, i) => seen.Add($"{i}:{item}"));
        Assert.Equal(new[] { "0:a", "1:b" }, seen);
    }

    [Fact]
    public void Paginate_is_one_based()
    {
        var items = Enumerable.Range(1, 25);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, items.Paginate(1, 10));
        Assert.Equal(new[] { 21, 22, 23, 24, 25 }, items.Paginate(3, 10));
        Assert.Empty(items.Paginate(4, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => items.Paginate(0, 10).ToList());
    }

    [Fact]
    public void Shuffle_keeps_all_elements_and_is_reproducible_with_a_seed()
    {
        var items = Enumerable.Range(1, 20).ToList();
        var a = items.Shuffle(new Random(42));
        var b = items.Shuffle(new Random(42));

        Assert.Equal(a, b);
        Assert.Equal(items, a.OrderBy(x => x));
        Assert.NotEqual(items, a);
    }

    [Fact]
    public void PickRandom()
    {
        var items = new[] { "x", "y", "z" };
        Assert.Contains(items.PickRandom(), items);
        Assert.Throws<InvalidOperationException>(() => Array.Empty<int>().PickRandom());
    }

    [Fact]
    public void AddRange_and_RemoveWhere_on_a_hash_set()
    {
        ICollection<int> set = new HashSet<int>();
        set.AddRange(Enumerable.Range(1, 10));
        var removed = set.RemoveWhere(n => n % 2 == 0);

        Assert.Equal(5, removed);
        Assert.Equal(new[] { 1, 3, 5, 7, 9 }, set.OrderBy(x => x));
    }

    [Fact]
    public void GetOrAdd_calls_the_factory_once()
    {
        var calls = 0;
        var cache = new Dictionary<string, int>();

        Assert.Equal(5, cache.GetOrAdd("hello", k => { calls++; return k.Length; }));
        Assert.Equal(5, cache.GetOrAdd("hello", k => { calls++; return 0; }));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Merge_with_and_without_overwrite()
    {
        var target = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 };
        var other = new Dictionary<string, int> { ["b"] = 20, ["c"] = 30 };

        var keep = new Dictionary<string, int>(target);
        keep.Merge(other, overwrite: false);
        target.Merge(other);

        Assert.Equal(20, target["b"]);
        Assert.Equal(2, keep["b"]);
        Assert.Equal(30, keep["c"]);
    }

    [Fact]
    public void WhereNotNull()
    {
        string?[] names = { "Ali", null, "Ayşe", null };
        Assert.Equal(new[] { "Ali", "Ayşe" }, names.WhereNotNull());
    }

    [Fact]
    public void IndexOf_with_predicate()
    {
        var items = new[] { 3, 8, 12, 5 };
        Assert.Equal(2, items.IndexOf(n => n > 10));
        Assert.Equal(-1, items.IndexOf(n => n > 100));
    }

    [Fact]
    public void JoinToString_with_last_separator()
    {
        var fruits = new[] { "elma", "armut", "muz" };
        Assert.Equal("elma, armut, muz", fruits.JoinToString());
        Assert.Equal("elma, armut ve muz", fruits.JoinToString(", ", " ve "));
        Assert.Equal("elma", new[] { "elma" }.JoinToString(", ", " ve "));
    }
}
