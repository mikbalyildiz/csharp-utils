using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace CSharp.Validation.Fluent;

/// <summary>Çiğnenmiş tek bir kural.</summary>
/// <param name="Property"><see cref="Validator{T}.RuleFor{TProperty}"/> metoduna verildiği haliyle özellik adı.</param>
/// <param name="Message">Neyin yanlış olduğu.</param>
public sealed record ValidationFailure(string Property, string Message);

/// <summary><see cref="Validator{T}.Validate"/> sonucu.</summary>
public sealed class ValidationResult
{
    internal ValidationResult(IReadOnlyList<ValidationFailure> errors) => Errors = errors;

    /// <summary>Çiğnenen her kural, kuralların tanımlandığı sırayla.</summary>
    public IReadOnlyList<ValidationFailure> Errors { get; }

    /// <summary>Hiçbir kural çiğnenmediğinde true.</summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>Özelliğe göre gruplanmış hatalar; çoğu arayüz kütüphanesinin beklediği biçim.</summary>
    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        Errors.GroupBy(e => e.Property).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
}

/// <summary>
/// Küçük, bağımlılıksız bir fluent doğrulayıcı.
/// </summary>
/// <example>
/// <code>
/// var validator = new Validator&lt;Customer&gt;()
///     .RuleFor(c =&gt; c.Name).NotEmpty().Length(2, 50)
///     .RuleFor(c =&gt; c.TcNo).Must(TcKimlik.IsValid).WithMessage("Geçersiz T.C. kimlik no")
///     .RuleFor(c =&gt; c.Email).Matches(@"@").WithMessage("E-posta eksik");
///
/// ValidationResult result = validator.Validate(customer);
/// </code>
/// </example>
public sealed class Validator<T>
{
    private readonly List<IRule> _rules = new();

    /// <summary>Bir özellik için kural zinciri başlatır.</summary>
    public RuleBuilder<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var name = property.Body is MemberExpression member ? member.Member.Name : property.ToString();
        var builder = new RuleBuilder<T, TProperty>(this, name, property.Compile());
        _rules.Add(builder);
        return builder;
    }

    /// <summary>Her kuralı <paramref name="instance"/> üzerinde çalıştırır.</summary>
    public ValidationResult Validate(T instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var errors = new List<ValidationFailure>();
        foreach (var rule in _rules)
            rule.Check(instance, errors);
        return new ValidationResult(errors);
    }

    internal interface IRule
    {
        void Check(T instance, List<ValidationFailure> errors);
    }
}

/// <summary>Bir özelliğin kontrollerini toplar. <see cref="Validator{T}.RuleFor{TProperty}"/> tarafından döndürülür.</summary>
public sealed class RuleBuilder<T, TProperty> : Validator<T>.IRule
{
    private readonly Validator<T> _parent;
    private readonly string _name;
    private readonly Func<T, TProperty> _getter;
    private readonly List<(Func<TProperty, bool> Test, string Message)> _checks = new();

    internal RuleBuilder(Validator<T> parent, string name, Func<T, TProperty> getter)
    {
        _parent = parent;
        _name = name;
        _getter = getter;
    }

    /// <summary>Null, boş dizgi, yalnızca boşluk ve boş koleksiyonlarda başarısız olur.</summary>
    public RuleBuilder<T, TProperty> NotEmpty() =>
        Add(value => value switch
        {
            null => false,
            string s => !string.IsNullOrWhiteSpace(s),
            System.Collections.IEnumerable e => e.GetEnumerator().MoveNext(),
            _ => true,
        }, $"{_name} boş olamaz.");

    /// <summary>Dizgi uzunluğu <paramref name="min"/> ile <paramref name="max"/> arasında olmalı.</summary>
    public RuleBuilder<T, TProperty> Length(int min, int max) =>
        Add(value => value is string s && s.Length >= min && s.Length <= max,
            $"{_name} {min} ile {max} karakter arasında olmalı.");

    /// <summary>Dizgi <paramref name="pattern"/> düzenli ifadesine uymalı.</summary>
    public RuleBuilder<T, TProperty> Matches(string pattern)
    {
        var regex = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        return Add(value => value is string s && regex.IsMatch(s), $"{_name} biçimi geçersiz.");
    }

    /// <summary>Değer <paramref name="predicate"/> koşulunu sağlamalı.</summary>
    public RuleBuilder<T, TProperty> Must(Func<TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Add(predicate, $"{_name} geçersiz.");
    }

    /// <summary>En son eklenen kontrolün mesajını değiştirir.</summary>
    /// <exception cref="InvalidOperationException">Henüz hiç kontrol eklenmedi.</exception>
    public RuleBuilder<T, TProperty> WithMessage(string message)
    {
        if (_checks.Count == 0)
            throw new InvalidOperationException("WithMessage must follow a check such as NotEmpty().");
        _checks[^1] = (_checks[^1].Test, message);
        return this;
    }

    /// <summary>Sıradaki özellikle devam eder.</summary>
    public RuleBuilder<T, TNext> RuleFor<TNext>(Expression<Func<T, TNext>> property) =>
        _parent.RuleFor(property);

    /// <summary>Şu ana kadar tanımlanan tüm kurallarla doğrular.</summary>
    public ValidationResult Validate(T instance) => _parent.Validate(instance);

    /// <summary>Bütün bir zincirin doğrudan bir <see cref="Validator{T}"/> değişkenine atanmasını sağlar.</summary>
    public static implicit operator Validator<T>(RuleBuilder<T, TProperty> builder) =>
        builder._parent;

    void Validator<T>.IRule.Check(T instance, List<ValidationFailure> errors)
    {
        var value = _getter(instance);
        foreach (var (test, message) in _checks)
        {
            if (!test(value))
                errors.Add(new ValidationFailure(_name, message));
        }
    }

    private RuleBuilder<T, TProperty> Add(Func<TProperty, bool> test, string message)
    {
        _checks.Add((test, message));
        return this;
    }
}
