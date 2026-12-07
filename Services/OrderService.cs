using PracticeApi.Models;

namespace PracticeApi.Services;

public record PlaceOrderResult(bool Success, IReadOnlyList<string> Errors);
public record GetOrderResult(bool Success, IReadOnlyList<Order>? orders, IReadOnlyList<string> Errors);
public record GetOrdersResult(bool Success, IReadOnlyList<Order>? orders, int? Page, int? PageSize, int? TotalCount, IReadOnlyList<string> Errors);

public interface IOrderValidator
{
    IReadOnlyList<string> Validate(Order order);
}

public class OrderValidator : IOrderValidator
{
    public IReadOnlyList<string> Validate(Order order)
    {
        var errors = new List<string>();
        if (order.Total <= 0) errors.Add("Total must be greater than zero.");
        if (!order.CustomerEmail.Contains('@')) errors.Add("CustomerEmail must be a valid email.");
        return errors;
    }
}

public interface IOrderService
{
    Task<PlaceOrderResult> PlaceAsync(Order order);
    Task<GetOrderResult> Get(int orderId);
    Task<GetOrdersResult> GetOrders(int page, int? pageSize);
}

// Scoped: created once per HTTP request. A real version would also take a DbContext here.
public class OrderService(IOrderValidator validator, IOrderRepository orderRepository, IEmailSender email) : IOrderService
{
    
    public async Task<PlaceOrderResult> PlaceAsync(Order order)
    {
        var errors = validator.Validate(order);
        if (errors.Count > 0) return new PlaceOrderResult(false, errors);

        if (!orderRepository.Add(order))
            return new PlaceOrderResult(false, [$"Order {order.Id} already exists."]);

        await email.SendAsync(order.CustomerEmail, "Order placed", $"Order {order.Id}, total {order.Total:C}");
        return new PlaceOrderResult(true, []);
    }

    public async Task<GetOrderResult> Get(int orderId)
    {
        if(orderId <= 0) return new GetOrderResult(false, [], ["Order ID must be positive."]);
        var order = orderRepository.Get(orderId);
        return order != null ? new GetOrderResult(true, [order], []) : new GetOrderResult(false, [], ["Order not found."]);
    }

    public async Task<GetOrdersResult> GetOrders(int page, int? pageSize)
    {
        if (page <= 0) return new GetOrdersResult(false, [], null, null, null, ["Page number must be positive."]);
        if (pageSize.HasValue && (pageSize <= 0 || pageSize > 100)) return new GetOrdersResult(false, [], null, null, null, ["Page size must be positive and not exceed 100."]);
        return orderRepository.GetOrders(page, pageSize) is var orders
            ? new GetOrdersResult(true, [.. orders], page, pageSize ?? 10, orders.Count(), [])
            : new GetOrdersResult(false, [], null, null, null, ["No orders found."]);
    }
}
