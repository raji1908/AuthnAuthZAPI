using Microsoft.AspNetCore.Mvc;
using PracticeApi.Models;
using PracticeApi.Services;

namespace PracticeApi.Controllers;

// [ApiController] turns on API conventions: the body is bound from JSON automatically,
// and invalid model binding returns a 400 ProblemDetails before the action runs.
[ApiController]
[Route("orders")]
public class OrdersController(IOrderService orders) : ControllerBase
{
    // Controllers are created per request, so the scoped IOrderService can go in the constructor.
    [HttpPost]
    public async Task<IActionResult> Place(Order order)
    {
        var result = await orders.PlaceAsync(order);
        return result.Success
            ? Ok(new { message = "Order placed", order.Id })
            : BadRequest(new { errors = result.Errors });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var result = await orders.Get(id);
        return result != null && result.Success && result.orders?.Count > 0
            ? Ok(result.orders[0])
            : NotFound(new { error = $"Order {id} not found" });
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders(int page = 1, int? pageSize = null)
    {
        var result = await orders.GetOrders(page, pageSize);
        return result.Success
            ? Ok(result)
            : BadRequest(new { errors = result.Errors });
    }
}
