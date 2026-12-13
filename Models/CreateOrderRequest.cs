namespace CustomAdoNetDataService.Models;
public sealed class CreateOrderRequest
{
    public int CustomerId { get; set; }
    public List<OrderItemRequest> Items { get; set; } = [];
}
public sealed class OrderItemRequest { public int ProductId { get; set; } public int Quantity { get; set; } }