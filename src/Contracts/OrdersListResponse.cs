namespace Contracts;

public sealed class OrdersListResponse
{
    public List<OrderDto> Items { get; set; } = [];

    public int Total { get; set; }
}
