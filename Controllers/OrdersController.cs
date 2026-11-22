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
    public IActionResult Get(int id)
    {
        return Ok(new Order()
        {
            Id = 101,
            CustomerEmail = "john.doe@example.com",
            Total = 100.00m
        });
    }
}
