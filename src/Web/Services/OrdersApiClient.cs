using System.Text.Json;
using Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<OrdersListResponse> ListAsync(
    int page = 1,
    int pageSize = 20,
    string? search = null,
    string sortBy = "id",
    string sortDir = "asc",
    CancellationToken ct = default)
    {
        string url = $"api/v1/orders?page={page}&pageSize={pageSize}";

        if (!string.IsNullOrWhiteSpace(search))
        {
            url += $"&search={Uri.EscapeDataString(search.Trim())}";
        }

        url += $"&sortBy={Uri.EscapeDataString(sortBy)}";
        url += $"&sortDir={Uri.EscapeDataString(sortDir)}";

        using var response = await http.GetAsync(url, ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content
            .ReadFromJsonAsync<OrdersListResponse>(ct)
            ?? new OrdersListResponse();
    }

    public async Task<OrderDto?> FindAsync(
    string id,
    CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/v1/orders/{Uri.EscapeDataString(id)}", ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content
            .ReadFromJsonAsync<OrderDto>(ct);
    }

    public async Task<OrderTotalResponse?> GetTotalAsync(
    string id,
    CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/v1/orders/{Uri.EscapeDataString(id)}/total", ct);

        await EnsureSuccessAsync(response, ct);

        return await response.Content
            .ReadFromJsonAsync<OrderTotalResponse>(ct);
    }

    public Task<ApiResult> CreateAsync(
    SaveOrderModel model,
    CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Post,
            "api/v1/orders",
            ToRequest(model),
            ct);
    }

    public Task<ApiResult> UpdateAsync(
        string id,
        SaveOrderModel model,
        CancellationToken ct = default)
    {
        return SendAsync(
            HttpMethod.Put,
            $"api/v1/orders/{Uri.EscapeDataString(id)}",
            ToRequest(model),
            ct);
    }

    public async Task<ApiResult> DeleteAsync(
    string id,
    CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync(
                $"api/v1/orders/{Uri.EscapeDataString(id)}", ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            return await ReadProblemAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(
                false,
                "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private static SaveOrderRequest ToRequest(SaveOrderModel model)
    {
        return new SaveOrderRequest(
            model.Customer,
            model.CreatedAt.GetValueOrDefault(),
            model.Lines.Select(line =>
                (SaveOrderLineRequest?)new SaveOrderLineRequest(
                    line.ProductId,
                    line.Name,
                    line.Price,
                    line.Quantity))
                .ToList());
    }

    private async Task<ApiResult> SendAsync(
    HttpMethod method,
    string url,
    SaveOrderRequest model,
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

            return await ReadProblemAsync(response, ct);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(
                false,
                "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        var problem = await ReadProblemAsync(response, ct);

        throw new ApiProblemException(
            problem.Message ?? "Помилка Api.");
    }

    private static async Task<ApiResult> ReadProblemAsync(
    HttpResponseMessage response,
    CancellationToken ct)
    {
        ValidationProblemResponse? problem = null;

        try
        {
            problem = await response.Content
                .ReadFromJsonAsync<ValidationProblemResponse>(ct);
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }

        return new ApiResult(
            false,
            problem?.Detail
                ?? problem?.Title
                ?? $"Сервер повернув {(int)response.StatusCode}.",
            problem?.Errors);
    }
}
