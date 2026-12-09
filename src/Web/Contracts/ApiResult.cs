namespace Web.Contracts;

// Результат запису до Api для сторінки: успіх, загальне повідомлення і помилки полів з 400.
public sealed record ApiResult(bool Ok, string? Message = null, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static ApiResult Success { get; } = new(true);
}

// Тіло помилки Api у форматі ProblemDetails (RFC 9457). Для 400 валідації є errors, для 409 — detail.
public sealed record ProblemResponse(string? Title, string? Detail, int? Status, Dictionary<string, string[]>? Errors);