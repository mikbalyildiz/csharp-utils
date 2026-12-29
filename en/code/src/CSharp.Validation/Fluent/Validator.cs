using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace CSharp.Validation.Fluent;

/// <summary>A single broken rule.</summary>
/// <param name="Property">The property name, as given to <see cref="Validator{T}.RuleFor{TProperty}"/>.</param>
/// <param name="Message">What is wrong with it.</param>
public sealed record ValidationFailure(string Property, string Message);

/// <summary>The outcome of <see cref="Validator{T}.Validate"/>.</summary>
public sealed class ValidationResult
{
    internal ValidationResult(IReadOnlyList<ValidationFailure> errors) => Errors = errors;

    /// <summary>Every broken rule, in the order the rules were declared.</summary>
    public IReadOnlyList<ValidationFailure> Errors { get; }

    /// <summary>True when no rule was broken.</summary>
    public bool IsValid => Errors.Count == 0;

    /// <summary>Errors grouped by property, the shape most UI frameworks expect.</summary>
    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        Errors.GroupBy(e => e.Property).ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
}

/// <summary>
/// A small, dependency-free fluent validator.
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

    /// <summary>Starts a chain of rules for one property.</summary>
    public RuleBuilder<T, TProperty> RuleFor<TProperty>(Expression<Func<T, TProperty>> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        var name = property.Body is MemberExpression member ? member.Member.Name : property.ToString();
        var builder = new RuleBuilder<T, TProperty>(this, name, property.Compile());
        _rules.Add(builder);
        return builder;
    }

    /// <summary>Runs every rule against <paramref name="instance"/>.</summary>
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

/// <summary>Collects the checks for one property. Returned by <see cref="Validator{T}.RuleFor{TProperty}"/>.</summary>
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

    /// <summary>Fails for null, empty strings, whitespace and empty collections.</summary>
    public RuleBuilder<T, TProperty> NotEmpty() =>
        Add(value => value switch
        {
            null => false,
            string s => !string.IsNullOrWhiteSpace(s),
            System.Collections.IEnumerable e => e.GetEnumerator().MoveNext(),
            _ => true,
        }, $"{_name} boş olamaz.");

    /// <summary>String length must be between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public RuleBuilder<T, TProperty> Length(int min, int max) =>
        Add(value => value is string s && s.Length >= min && s.Length <= max,
            $"{_name} {min} ile {max} karakter arasında olmalı.");

    /// <summary>String must match the regular expression <paramref name="pattern"/>.</summary>
    public RuleBuilder<T, TProperty> Matches(string pattern)
    {
        var regex = new Regex(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        return Add(value => value is string s && regex.IsMatch(s), $"{_name} biçimi geçersiz.");
    }

    /// <summary>Value must satisfy <paramref name="predicate"/>.</summary>
    public RuleBuilder<T, TProperty> Must(Func<TProperty, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Add(predicate, $"{_name} geçersiz.");
    }

    /// <summary>Replaces the message of the most recently added check.</summary>
    /// <exception cref="InvalidOperationException">No check has been added yet.</exception>
    public RuleBuilder<T, TProperty> WithMessage(string message)
    {
        if (_checks.Count == 0)
            throw new InvalidOperationException("WithMessage must follow a check such as NotEmpty().");
        _checks[^1] = (_checks[^1].Test, message);
        return this;
    }

    /// <summary>Continues with the next property.</summary>
    public RuleBuilder<T, TNext> RuleFor<TNext>(Expression<Func<T, TNext>> property) =>
        _parent.RuleFor(property);

    /// <summary>Validates using every rule declared so far.</summary>
    public ValidationResult Validate(T instance) => _parent.Validate(instance);

    /// <summary>Lets a whole chain be assigned straight to a <see cref="Validator{T}"/> variable.</summary>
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
