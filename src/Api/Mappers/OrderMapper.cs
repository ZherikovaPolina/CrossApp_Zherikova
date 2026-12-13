using Contracts;
using Core.Domain;

namespace Api.Mappers;

public static class OrderMapper
{
    public static OrderDto FromDomain(Order order)
    {
        var dto = order.ToDto();

        return new OrderDto(
            dto.Id,
            dto.CustomerId,
            (int)dto.Status,
            dto.Lines.Select(line => new OrderLineDto(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity)).ToList(),
            dto.CreatedAt);
    }
}
