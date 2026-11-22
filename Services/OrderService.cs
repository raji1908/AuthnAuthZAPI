using PracticeApi.Models;

namespace PracticeApi.Services;

public record PlaceOrderResult(bool Success, IReadOnlyList<string> Errors);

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
}

// Scoped: created once per HTTP request. A real version would also take a DbContext here.
public class OrderService(IOrderValidator validator, IEmailSender email) : IOrderService
{
    public async Task<PlaceOrderResult> PlaceAsync(Order order)
    {
        var errors = validator.Validate(order);
        if (errors.Count > 0) return new PlaceOrderResult(false, errors);

        // ...save the order here...
        await email.SendAsync(order.CustomerEmail, "Order placed", $"Order {order.Id}, total {order.Total:C}");
        return new PlaceOrderResult(true, []);
    }
}
