using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<OrdersListResponse> ListAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        return await http.GetFromJsonAsync<OrdersListResponse>(
            $"api/orders?page={page}&pageSize={pageSize}", ct)
            ?? new OrdersListResponse();
    }

    public async Task<OrderModel?> FindAsync(
        string id,
        CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/orders/{Uri.EscapeDataString(id)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<OrderModel>(ct);
    }

    public async Task<OrderTotalResponse?> GetTotalAsync(
        string id,
        CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/orders/{Uri.EscapeDataString(id)}/total", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<OrderTotalResponse>(ct);
    }

    public Task<ApiResult> CreateAsync(
        SaveOrderModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Post,
            "api/orders",
            model,
            ct);
    }

    public Task<ApiResult> UpdateAsync(
        string id,
        SaveOrderModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Put,
            $"api/orders/{Uri.EscapeDataString(id)}",
            model,
            ct);
    }

    private async Task<ApiResult> SendAsync(
        HttpMethod method,
        string url,
        SaveOrderModel model,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model)
            };

            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ApiResult(
                    false,
                    "Замовлення не знайдено — можливо, його вже видалили.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var conflict = await response.Content
                    .ReadFromJsonAsync<ValidationProblemResponse>(ct);

                return new ApiResult(
                    false,
                    conflict?.Detail
                    ?? conflict?.Title
                    ?? "Виник конфлікт під час виконання операції.");
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                return new ApiResult(
                    false,
                    $"Сервер повернув {(int)response.StatusCode}.");
            }

            var problem = await response.Content
                .ReadFromJsonAsync<ValidationProblemResponse>(ct);

            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(
                false,
                "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}