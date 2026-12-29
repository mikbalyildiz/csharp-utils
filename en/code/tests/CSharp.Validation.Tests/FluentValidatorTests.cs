using CSharp.Validation.Fluent;
using CSharp.Validation.Turkey;

namespace CSharp.Validation.Tests;

public class FluentValidatorTests
{
    private sealed record Student(string Name, string TcNo, string Email, List<string> Courses);

    private static readonly Validator<Student> StudentValidator = new Validator<Student>()
        .RuleFor(s => s.Name).NotEmpty().Length(2, 40)
        .RuleFor(s => s.TcNo).Must(TcKimlik.IsValid).WithMessage("Geçersiz T.C. kimlik no.")
        .RuleFor(s => s.Email).Matches(@"@ogr\.edu\.tr$").WithMessage("Okul e-postası gerekli.")
        .RuleFor(s => s.Courses).NotEmpty();

    [Fact]
    public void Valid_instance_has_no_errors()
    {
        var student = new Student("Ayşe", "10000000146", "ayse@ogr.edu.tr", new() { "Veri Yapıları" });

        var result = StudentValidator.Validate(student);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Every_broken_rule_is_reported_in_order()
    {
        var student = new Student("", "123", "ayse@gmail.com", new());

        var result = StudentValidator.Validate(student);

        Assert.False(result.IsValid);
        Assert.Equal(
            new[] { "Name", "Name", "TcNo", "Email", "Courses" },
            result.Errors.Select(e => e.Property));
        Assert.Equal("Name boş olamaz.", result.Errors[0].Message);
        Assert.Equal("Name 2 ile 40 karakter arasında olmalı.", result.Errors[1].Message);
        Assert.Equal("Geçersiz T.C. kimlik no.", result.Errors[2].Message);
    }

    [Fact]
    public void ToDictionary_groups_messages_by_property()
    {
        var result = StudentValidator.Validate(new Student("", "10000000146", "a@ogr.edu.tr", new() { "x" }));

        var dictionary = result.ToDictionary();

        Assert.Single(dictionary);
        Assert.Equal(2, dictionary["Name"].Length);
    }

    [Fact]
    public void WithMessage_requires_a_preceding_check()
    {
        var validator = new Validator<Student>();
        Assert.Throws<InvalidOperationException>(() => validator.RuleFor(s => s.Name).WithMessage("x"));
    }
}
