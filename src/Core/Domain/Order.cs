using Core;
using Core.Dto;

namespace Core.Domain;

public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    public string Id { get; }
    public string CustomerId { get; }
    public DateTimeOffset CreatedAt { get; private set; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderLine> Lines =>
        _lines.AsReadOnly();

    public decimal Total =>
        _lines.Sum(line => line.Price * line.Quantity);

    private Order(
        string id,
        string customerId)
    {
        Id = id;
        CustomerId = customerId;
        CreatedAt = DateTimeOffset.UtcNow;
        Status = OrderStatus.Draft;
    }

    public static Order Create(string customerId)
    {
        return CreateWithId(
            Guid.NewGuid().ToString(),
            customerId);
    }

    public void SetCreatedAt(DateTimeOffset createdAt)
    {
        if (createdAt == default)
            throw new ArgumentException(
                "Дата створення обов'язкова",
                nameof(createdAt));

        CreatedAt = createdAt;
    }

    private static Order CreateWithId(
        string id,
        string customerId)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException(
                "Ідентифікатор замовлення обов'язковий",
                nameof(id));

        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException(
                "Ідентифікатор клієнта обов'язковий",
                nameof(customerId));

        return new Order(
            id.Trim(),
            customerId.Trim());
    }

    public void AddLine(
        string productId,
        string name,
        decimal price,
        int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException(
                Status == OrderStatus.Confirmed
                    ? "Замовлення вже підтверджено"
                    : $"До замовлення {Id} у стані {Status} не можна додавати рядки");

        _lines.Add(OrderLine.Create(
            productId,
            name,
            price,
            quantity));
    }

    public void Confirm()
    {
        if (Status == OrderStatus.Confirmed)
            throw new DomainException(
                "Замовлення вже підтверджено");

        if (Status == OrderStatus.Cancelled)
            throw new DomainException(
                $"Скасоване замовлення {Id} не можна підтвердити");

        if (_lines.Count == 0)
            throw new DomainException(
                $"Замовлення {Id} не можна підтвердити, оскільки воно не містить товарів");

        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        Status = Status switch
        {
            OrderStatus.Draft => OrderStatus.Cancelled,

            OrderStatus.Confirmed => OrderStatus.Cancelled,

            OrderStatus.Cancelled => throw new DomainException(
                $"Замовлення {Id} вже скасоване"),

            _ => throw new DomainException(
                $"Невідомий стан замовлення {Id}")
        };
    }

    public OrderDto ToDto()
    {
        IReadOnlyList<OrderLineDto> lines = _lines
            .Select(line => new OrderLineDto(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity))
            .ToList()
            .AsReadOnly();

        return new OrderDto(
    Id,
    CustomerId,
    Status,
    lines,
    CreatedAt);
    }

    public static Order FromDto(OrderDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        Order order = CreateWithId(
            dto.Id,
            dto.CustomerId);

        if (dto.CreatedAt is { } createdAt)
            order.SetCreatedAt(createdAt);

        foreach (OrderLineDto line in dto.Lines)
        {
            order.AddLine(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity);
        }

        switch (dto.Status)
        {
            case OrderStatus.Draft:
                break;

            case OrderStatus.Confirmed:
                order.Confirm();
                break;

            case OrderStatus.Cancelled:
                order.Cancel();
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(dto),
                    dto.Status,
                    "Невідомий статус замовлення");
        }

        return order;
    }
}
