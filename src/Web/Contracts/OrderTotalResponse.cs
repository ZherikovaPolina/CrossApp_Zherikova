namespace Web.Contracts;

public sealed record OrderTotalResponse(
    string OrderId,
    decimal Total);