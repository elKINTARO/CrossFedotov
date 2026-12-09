namespace Web.Contracts;

// Як показати статус з Api: лише підписи й кольори, жодних бізнес-правил.
public static class OrderStatusView
{
    public static string Text(string status) => status switch
    {
        "Draft" => "Чернетка",
        "Confirmed" => "Підтверджено",
        "Cancelled" => "Скасовано",
        _ => status
    };

    public static string Badge(string status) => status switch
    {
        "Draft" => "text-bg-secondary",
        "Confirmed" => "text-bg-success",
        "Cancelled" => "text-bg-danger",
        _ => "text-bg-light"
    };
}