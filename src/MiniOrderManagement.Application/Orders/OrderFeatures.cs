using FluentValidation;
using MediatR;

namespace MiniOrderManagement.Application.Orders;

public sealed record CreateOrderCommand(CreateOrderRequest Request) : IRequest<CreateOrderResponse>;

public sealed record CancelOrderCommand(Guid Id) : IRequest;

public sealed record GetOrderByIdQuery(Guid Id) : IRequest<OrderResponse?>;

public sealed record GetOrdersQuery(OrderSearchRequest Request) : IRequest<OrderSearchResponse>;

internal sealed class CreateOrderHandler(IOrderService service)
    : IRequestHandler<CreateOrderCommand, CreateOrderResponse>
{
    public Task<CreateOrderResponse> Handle(
        CreateOrderCommand command,
        CancellationToken cancellationToken
    ) => service.CreateAsync(command.Request, cancellationToken);
}

internal sealed class CancelOrderHandler(IOrderService service)
    : IRequestHandler<CancelOrderCommand>
{
    public Task Handle(CancelOrderCommand command, CancellationToken cancellationToken) =>
        service.CancelAsync(command.Id, cancellationToken);
}

internal sealed class GetOrderByIdHandler(IOrderService service)
    : IRequestHandler<GetOrderByIdQuery, OrderResponse?>
{
    public Task<OrderResponse?> Handle(
        GetOrderByIdQuery query,
        CancellationToken cancellationToken
    ) => service.GetAsync(query.Id, cancellationToken);
}

internal sealed class GetOrdersHandler(IOrderService service)
    : IRequestHandler<GetOrdersQuery, OrderSearchResponse>
{
    public Task<OrderSearchResponse> Handle(
        GetOrdersQuery query,
        CancellationToken cancellationToken
    ) => service.SearchAsync(query.Request, cancellationToken);
}

internal sealed class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.Request.CustomerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Request.CustomerEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.Request.Items).NotEmpty();
        RuleForEach(x => x.Request.Items)
            .ChildRules(item =>
            {
                item.RuleFor(x => x.ProductId).NotEmpty();
                item.RuleFor(x => x.Quantity).GreaterThan(0);
            });
    }
}

internal sealed class CancelOrderValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderValidator() => RuleFor(x => x.Id).NotEmpty();
}
