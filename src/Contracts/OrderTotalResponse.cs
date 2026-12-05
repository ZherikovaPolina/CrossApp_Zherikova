namespace Contracts;

public sealed record OrderTotalResponse(
    string OrderId,
    decimal Total);
    