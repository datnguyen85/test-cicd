using MediatR;
using Microsoft.AspNetCore.Mvc;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Orders;

namespace MiniOrderManagement.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken
    )
    {
        var order = await sender.Send(new CreateOrderCommand(request), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpGet]
    public Task<OrderSearchResponse> Search(
        [FromQuery] OrderSearchRequest request,
        CancellationToken cancellationToken
    ) => sender.Send(new GetOrdersQuery(request), cancellationToken);

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelOrderCommand(id), cancellationToken);
        return NoContent();
    }
}
