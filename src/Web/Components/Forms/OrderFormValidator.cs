using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Web.Contracts;

namespace Web.Components.Forms;

// Помилки, які DataAnnotationsValidator сам не показує:
//  1) атрибути рядків замовлення — він не заходить у вкладену колекцію Lines;
//  2) словник errors з відповіді 400 Api — ключі "CustomerId", "Lines", "Lines[0].ProductName" стають
//     повідомленнями біля відповідних полів форми.
public sealed partial class OrderFormValidator : ComponentBase, IDisposable
{
    private EditContext? _context;
    private ValidationMessageStore? _store;

    [CascadingParameter] private EditContext? CurrentEditContext { get; set; }

    private OrderFormModel Model => (OrderFormModel)_context!.Model;

    protected override void OnParametersSet()
    {
        if (CurrentEditContext is null)
            throw new InvalidOperationException($"{nameof(OrderFormValidator)} має бути всередині EditForm.");

        if (ReferenceEquals(CurrentEditContext, _context))
            return;

        Detach();
        _context = CurrentEditContext;
        _store = new ValidationMessageStore(_context);
        _context.OnValidationRequested += OnValidationRequested;
        _context.OnFieldChanged += OnFieldChanged;
    }

    // Клієнтська перевірка рядків: ті самі DataAnnotations, але для кожного елемента Lines.
    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs e)
    {
        _store!.Clear();
        foreach (OrderLineFormModel line in Model.Lines)
        {
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(line, new ValidationContext(line), results, validateAllProperties: true);
            foreach (ValidationResult result in results)
                foreach (string member in result.MemberNames)
                    _store.Add(new FieldIdentifier(line, member), result.ErrorMessage ?? "Некоректне значення.");
        }
    }

    // Користувач виправляє поле — його стара помилка (клієнтська чи серверна) зникає.
    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        _store!.Clear(e.FieldIdentifier);
        _context!.NotifyValidationStateChanged();
    }

    // Помилки 400 від Api → біля полів. Повертає повідомлення, яким не знайшлося поля (наприклад, "body").
    public IReadOnlyList<string> ShowServerErrors(IReadOnlyDictionary<string, string[]> errors)
    {
        _store!.Clear();
        var unmatched = new List<string>();

        foreach ((string key, string[] messages) in errors)
        {
            FieldIdentifier? field = ToField(key);
            foreach (string message in messages)
            {
                if (field is { } f)
                    _store.Add(f, message);
                else
                    unmatched.Add($"{key}: {message}");
            }
        }

        _context!.NotifyValidationStateChanged();
        return unmatched;
    }

    public void Clear()
    {
        _store?.Clear();
        _context?.NotifyValidationStateChanged();
    }

    private FieldIdentifier? ToField(string key)
    {
        if (key.Equals(nameof(OrderFormModel.CustomerId), StringComparison.OrdinalIgnoreCase))
            return new FieldIdentifier(Model, nameof(OrderFormModel.CustomerId));
        if (key.Equals(nameof(OrderFormModel.Lines), StringComparison.OrdinalIgnoreCase))
            return new FieldIdentifier(Model, nameof(OrderFormModel.Lines));

        Match match = LineKey().Match(key);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out int index) || index >= Model.Lines.Count)
            return null;

        // "Lines[0].productName" → властивість ProductName рядка 0 (регістр у ключі може бути будь-який).
        string? property = typeof(OrderLineFormModel).GetProperties()
            .Select(p => p.Name)
            .FirstOrDefault(n => n.Equals(match.Groups[2].Value, StringComparison.OrdinalIgnoreCase));

        return property is null ? null : new FieldIdentifier(Model.Lines[index], property);
    }

    [GeneratedRegex(@"^Lines\[(\d+)\]\.(\w+)$", RegexOptions.IgnoreCase)]
    private static partial Regex LineKey();

    private void Detach()
    {
        if (_context is null)
            return;

        _context.OnValidationRequested -= OnValidationRequested;
        _context.OnFieldChanged -= OnFieldChanged;
    }

    public void Dispose() => Detach();
}