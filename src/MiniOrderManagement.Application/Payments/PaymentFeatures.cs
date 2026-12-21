using FluentValidation;
using MediatR;

namespace MiniOrderManagement.Application.Payments;

public sealed record PayOrderCommand(Guid OrderId, PayOrderRequest Request)
    : IRequest<PaymentResponse>;

internal sealed class PayOrderHandler(IPaymentService service)
    : IRequestHandler<PayOrderCommand, PaymentResponse>
{
    public Task<PaymentResponse> Handle(
        PayOrderCommand command,
        CancellationToken cancellationToken
    ) => service.PayAsync(command.OrderId, command.Request, cancellationToken);
}

internal sealed class PayOrderValidator : AbstractValidator<PayOrderCommand>
{
    public PayOrderValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Request.Method).IsInEnum();
    }
}
