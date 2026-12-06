namespace CSharp.Result;

/// <summary>
/// Bir işlemin neden başarısız olduğunu anlatır. Hatalar birer değerdir:
/// <see cref="Code"/> ve <see cref="Message"/> ile karşılaştırılırlar, asla fırlatılmazlar.
/// </summary>
/// <param name="Code"><c>"user.not_found"</c> gibi, makinenin okuyabileceği kalıcı bir kod.</param>
/// <param name="Message">İnsanın okuyabileceği bir açıklama.</param>
public sealed record Error(string Code, string Message)
{
    /// <summary>Doğrulamadan geçemeyen girdi için bir hata oluşturur.</summary>
    public static Error Validation(string message, string code = "validation") => new(code, message);

    /// <summary>Bulunamayan bir kaynak için bir hata oluşturur.</summary>
    public static Error NotFound(string message, string code = "not_found") => new(code, message);

    /// <summary>Beklenmeyen bir exception'dan bir hata oluşturur.</summary>
    public static Error FromException(Exception exception) =>
        new("unexpected", exception.Message);

    /// <inheritdoc />
    public override string ToString() => $"{Code}: {Message}";
}
