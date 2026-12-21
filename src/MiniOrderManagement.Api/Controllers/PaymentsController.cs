using MediatR;
using Microsoft.AspNetCore.Mvc;
using MiniOrderManagement.Application.Payments;

namespace MiniOrderManagement.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:guid}/payments")]
public sealed class PaymentsController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Pay(
        Guid orderId,
        PayOrderRequest request,
        CancellationToken cancellationToken
    )
    {
        var payment = await sender.Send(new PayOrderCommand(orderId, request), cancellationToken);
        return Ok(payment);
    }
}
