using System.Collections.Concurrent;
using PracticeApi.Models;

namespace PracticeApi.Services;

public interface IOrderRepository
{
    /// <summary>Saves the order. Returns false if an order with the same id already exists.</summary>
    bool Add(Order order);

    /// <summary>Returns the order with this id, or null if it doesn't exist.</summary>
    Order? Get(int orderId);

    /// <summary>Returns a paginated list of orders.</summary>
    /// <param name="page">The page number (1-based).</param>
    /// <param name="pageSize">The number of orders per page. If null, a default page size is used.</param>
    IEnumerable<Order> GetOrders(int page, int? pageSize);

}

// Registered as a singleton, so the dictionary must be thread-safe.
public class OrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<int, Order> _orders = new(
    [
        KeyValuePair.Create(101, new Order { Id = 101, CustomerEmail = "john.doe@example.com", Total = 100.00m }),
        KeyValuePair.Create(102, new Order { Id = 102, CustomerEmail = "test@gmail.com", Total = 50.00m }),
    ]);

    public bool Add(Order order) => _orders.TryAdd(order.Id, order);

    public Order? Get(int orderId) => _orders.GetValueOrDefault(orderId);

    public IEnumerable<Order> GetOrders(int page, int? pageSize)
    {
        // ConcurrentDictionary has no stable enumeration order, so sort by Id for consistent paging.
        return _orders.Values.OrderBy(o => o.Id).Skip((page - 1) * (pageSize ?? 10)).Take(pageSize ?? 10);
    }
}
