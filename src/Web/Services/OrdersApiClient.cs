using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

// Типізований клієнт Api. Адресу задає Program.cs з конфігурації (BaseAddress), тут лише відносні шляхи.
// Читання кидає HttpRequestException (сторінка показує «Api недоступний»), запис повертає ApiResult.
public sealed class OrdersApiClient(HttpClient http)
{
    public const string Unavailable = "Api недоступний. Перевірте, чи запущено src/Api.";

    // [дод 2] Пошук, сортування і сторінки рахує Api — UI лише передає query-параметри.
    public async Task<PagedResponse<OrderResponse>> ListAsync(
        string? search, string sort, int page, int pageSize, CancellationToken ct = default)
    {
        var query = new List<string> { $"page={page}", $"pageSize={pageSize}", $"sort={Uri.EscapeDataString(sort)}" };
        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");

        return await http.GetFromJsonAsync<PagedResponse<OrderResponse>>($"api/orders?{string.Join('&', query)}", ct)
               ?? new PagedResponse<OrderResponse>([], 0, page, pageSize);
    }

    // 404 — не виняток, а нормальна відповідь «такого замовлення немає».
    public async Task<OrderResponse?> FindAsync(string id, CancellationToken ct = default)
    {
        using HttpResponseMessage response = await http.GetAsync($"api/orders/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderResponse>(ct);
    }

    public Task<ApiResult> CreateAsync(SaveOrderRequest request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/orders", request, ct);

    public Task<ApiResult> UpdateAsync(string id, SaveOrderRequest request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/orders/{Uri.EscapeDataString(id)}", request, ct);

    // [дод 1] Видалення.
    public Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Delete, $"api/orders/{Uri.EscapeDataString(id)}", body: null, ct);

    // Зміна стану: повторне підтвердження Api відхилить з 409.
    public Task<ApiResult> ConfirmAsync(string id, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, $"api/orders/{Uri.EscapeDataString(id)}/confirm", body: null, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = JsonContent.Create(body);

            using HttpResponseMessage response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return ApiResult.Success;

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Замовлення не знайдено — можливо, його вже видалили.");

            ProblemResponse? problem = await ReadProblemAsync(response, ct);
            return response.StatusCode switch
            {
                // 400 з errors — помилки полів (показуємо біля полів); без errors — кривий запит.
                HttpStatusCode.BadRequest when problem?.Errors is { Count: > 0 } =>
                    new ApiResult(false, "Дані не пройшли перевірку.", problem.Errors),
                HttpStatusCode.BadRequest =>
                    new ApiResult(false, problem?.Detail ?? "Некоректний запит."),
                // 409 — правило домену: окремим загальним повідомленням, а не біля поля.
                HttpStatusCode.Conflict =>
                    new ApiResult(false, problem?.Detail ?? "Операція суперечить поточному стану замовлення."),
                _ => new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.")
            };
        }
        catch (HttpRequestException)            // Api не запущений або недоступний по мережі
        {
            return new ApiResult(false, Unavailable);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)   // спрацював Timeout, а не скасування
        {
            return new ApiResult(false, "Api не відповідає. Спробуйте ще раз.");
        }
    }

    private static async Task<ProblemResponse?> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
        }
        catch (JsonException)   // тіло не JSON — лишається загальне повідомлення з кодом
        {
            return null;
        }
    }
}