namespace Web.Contracts;

public sealed class OrdersListResponse
{
    public List<OrderModel> Items { get; set; } = [];

    public int Total { get; set; }
}