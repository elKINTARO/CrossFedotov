namespace Core.Domain;

// lab12 [дод 2]: порядок сторінки замовлень. Сортує Core (OrderService.FindPage), а не UI:
// клієнт лише передає параметр sort у запиті до Api.
public enum OrderSort
{
    DateAsc,
    DateDesc,
    TotalAsc,
    TotalDesc,
    CustomerAsc,
    CustomerDesc
}