using Api.Mappers;
using Api.Validation;
using Contracts;
using Core.Abstractions;
using Core.Domain;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders");

        // GET: список замовлень із пагінацією, пошуком та сортуванням
        group.MapGet("/", async (
            int? page,
            int? pageSize,
            string? search,
            string? sortBy,
            string? sortDir,
            IOrderStore store,
            CancellationToken ct) =>
        {
            int currentPage = page ?? 1;
            int currentPageSize = pageSize ?? 20;

            if (currentPage < 1 || currentPageSize < 1 || currentPageSize > 100)
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["pagination"] =
                        [
                            "page має бути >= 1, а pageSize — від 1 до 100."
                        ]
                    });
            }

            string sortField = sortBy?.Trim().ToLowerInvariant() ?? "id";
            string direction = sortDir?.Trim().ToLowerInvariant() ?? "asc";

            if (sortField is not ("id" or "customer" or "date" or "total"))
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["sortBy"] =
                        [
                            "Допустимі значення: id, customer, date, total."
                        ]
                    });
            }

            if (direction is not ("asc" or "desc"))
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["sortDir"] =
                        [
                            "Допустимі значення: asc або desc."
                        ]
                    });
            }
            // TEMP: перевірка скасування запиту
            await Task.Delay(1000, ct);

            var orders = await store.ListAsync(ct);

            var query = orders.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();

                query = query.Where(o =>
                    o.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    o.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            var filtered = query.ToList();

            int total = filtered.Count;

            var sorted = (sortField, direction) switch
            {
                ("customer", "asc") => filtered.OrderBy(
                    o => o.CustomerId, StringComparer.OrdinalIgnoreCase),

                ("customer", "desc") => filtered.OrderByDescending(
                    o => o.CustomerId, StringComparer.OrdinalIgnoreCase),

                ("date", "asc") => filtered.OrderBy(o => o.CreatedAt),

                ("date", "desc") => filtered.OrderByDescending(o => o.CreatedAt),

                ("total", "asc") => filtered.OrderBy(o => o.Total),

                ("total", "desc") => filtered.OrderByDescending(o => o.Total),

                ("id", "desc") => filtered.OrderByDescending(o => o.Id),

                _ => filtered.OrderBy(o => o.Id)
            };

            var items = sorted
                .ThenBy(o => o.Id)
                .Skip((int)Math.Min(
                    ((long)currentPage - 1) * currentPageSize,
                    int.MaxValue))
                .Take(currentPageSize)
                .Select(o => OrderMapper.FromDomain(o))
                .ToList();

            return Results.Ok(new OrdersListResponse
            {
                Items = items,
                Total = total
            });
        })
        .Produces<OrdersListResponse>(StatusCodes.Status200OK)
        .ProducesValidationProblem();

        // GET: замовлення за ID
        group.MapGet("/{id}", async (
            string id,
            IOrderStore store,
            CancellationToken ct) =>
        {
            // TEMP: перевірка скасування запиту
            await Task.Delay(1000, ct);
            var order = await store.GetByIdAsync(id, ct);

            return order is null
                ? OrderNotFound(id)
               : Results.Ok(OrderMapper.FromDomain(order));
        })
        .Produces<OrderDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        // POST: створення замовлення
        group.MapPost("/", async (
            SaveOrderRequest request,
            IOrderStore store,
            CancellationToken ct) =>
        {
            var order = CreateOrder(request);

            await store.AddAsync(order, ct);

            return Results.Created(
    $"/api/orders/{order.Id}",
    OrderMapper.FromDomain(order));
        })
        .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>()
.Produces<OrderDto>(StatusCodes.Status201Created)
.ProducesValidationProblem();

        // PUT: оновлення замовлення
        group.MapPut("/{id}", async (
            string id,
            SaveOrderRequest request,
            IOrderStore store,
            CancellationToken ct) =>
        {
            var existing = await store.GetByIdAsync(id, ct);

            if (existing is null)
                return OrderNotFound(id);

            var replacement = CreateOrder(request);

            var dto = replacement.ToDto() with { Id = id };
            replacement = Order.FromDto(dto);

            await store.UpdateAsync(replacement, ct);

            return Results.Ok(OrderMapper.FromDomain(replacement));
        })
.AddEndpointFilter<ValidationFilter<SaveOrderRequest>>()
.Produces<OrderDto>(StatusCodes.Status200OK)
.ProducesValidationProblem()
.ProducesProblem(StatusCodes.Status404NotFound);

        // POST: підтвердження замовлення
        group.MapPost("/{id}/confirm", async (
            string id,
            IOrderStore store,
            CancellationToken ct) =>
        {
            var order = await store.GetByIdAsync(id, ct);

            if (order is null)
                return OrderNotFound(id);

            order.Confirm();

            await store.UpdateAsync(order, ct);

            return Results.Ok(OrderMapper.FromDomain(order));
        })
        .Produces<OrderDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        // DELETE: видалення замовлення
        group.MapDelete("/{id}", async (
            string id,
            IOrderStore store,
            CancellationToken ct) =>
        {
            bool removed = await store.RemoveAsync(id, ct);

            return removed
                ? Results.NoContent()
                : OrderNotFound(id);
        })
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);

        // GET: загальна сума замовлення
        group.MapGet("/{id}/total", async (
            string id,
            IOrderStore store,
            CancellationToken ct) =>
        {
            var order = await store.GetByIdAsync(id, ct);

            return order is null
    ? OrderNotFound(id)
    : Results.Ok(new OrderTotalResponse(
        order.Id,
        order.Total));
        })
        .Produces<OrderTotalResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static IResult OrderNotFound(string id)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Замовлення не знайдено",
            detail: $"Замовлення з ID {id} не існує.");
    }

    private static Order CreateOrder(SaveOrderRequest request)
    {
        var order = Order.Create(request.Customer!);

        order.SetCreatedAt(request.CreatedAt);

        foreach (var line in request.Lines!)
        {
            order.AddLine(
                line!.ProductId!,
                line.Name!,
                line.Price,
                line.Quantity);
        }

        return order;
    }
}
