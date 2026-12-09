using CrossApp.Contracts;
using FluentValidation;

namespace Api.Validation;

// [дод 2] Правила для тіла POST/PUT. Порушення → 400 з переліком полів (ValidationProblemDetails).
public sealed class SaveOrderRequestValidator : AbstractValidator<SaveOrderRequest>
{
    public const int MaxLines = 50;

    public SaveOrderRequestValidator()
    {
        RuleFor(r => r.CustomerId)
            .NotEmpty().WithMessage("Клієнт обов'язковий.")
            .MaximumLength(20).WithMessage("Id клієнта — до 20 символів.");

        // Варіант «Замовлення»: lines не може бути порожнім.
        RuleFor(r => r.Lines)
            .NotEmpty().WithMessage("Замовлення має містити хоча б один рядок.");

        RuleFor(r => r.Lines)
            .Must(lines => lines is null || lines.Count <= MaxLines).WithMessage($"Не більше {MaxLines} рядків.");

        RuleForEach(r => r.Lines)
            .NotNull().WithMessage("Рядок не може бути null.")
            .SetValidator(new SaveOrderLineRequestValidator());
    }
}

public sealed class SaveOrderLineRequestValidator : AbstractValidator<SaveOrderLineRequest>
{
    public SaveOrderLineRequestValidator()
    {
        RuleFor(l => l.ProductId)
            .NotEmpty().WithMessage("Id товару обов'язковий.")
            .MaximumLength(20).WithMessage("Id товару — до 20 символів.");

        RuleFor(l => l.ProductName)
            .NotEmpty().WithMessage("Назва товару обов'язкова.")
            .MaximumLength(200).WithMessage("Назва товару — до 200 символів.");

        RuleFor(l => l.Price)
            .GreaterThan(0m).WithMessage("Ціна має бути додатною.");

        RuleFor(l => l.Quantity)
            .InclusiveBetween(1, 1000).WithMessage("Кількість — від 1 до 1000.");
    }
}