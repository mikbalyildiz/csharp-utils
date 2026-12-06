namespace CSharp.Result;

/// <summary>
/// Describes why an operation failed. Errors are values: they are compared
/// by <see cref="Code"/> and <see cref="Message"/>, never thrown.
/// </summary>
/// <param name="Code">A stable, machine readable code such as <c>"user.not_found"</c>.</param>
/// <param name="Message">A human readable explanation.</param>
public sealed record Error(string Code, string Message)
{
    /// <summary>Creates an error for input that failed validation.</summary>
    public static Error Validation(string message, string code = "validation") => new(code, message);

    /// <summary>Creates an error for a missing resource.</summary>
    public static Error NotFound(string message, string code = "not_found") => new(code, message);

    /// <summary>Creates an error from an unexpected exception.</summary>
    public static Error FromException(Exception exception) =>
        new("unexpected", exception.Message);

    /// <inheritdoc />
    public override string ToString() => $"{Code}: {Message}";
}
