namespace Web.Contracts;

public sealed class OrderModel
{
    public string Id { get; set; } = "";

    public string CustomerId { get; set; } = "";

    public int Status { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<OrderLineModel> Lines { get; set; } = [];
}