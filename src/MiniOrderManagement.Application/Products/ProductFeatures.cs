using FluentValidation;
using MediatR;

namespace MiniOrderManagement.Application.Products;

public sealed record CreateProductCommand(CreateProductRequest Request) : IRequest<ProductResponse>;

public sealed record UpdateProductCommand(Guid Id, UpdateProductRequest Request)
    : IRequest<ProductResponse?>;

public sealed record GetProductByIdQuery(Guid Id) : IRequest<ProductResponse?>;

public sealed record GetProductsQuery : IRequest<IReadOnlyList<ProductResponse>>;

internal sealed class CreateProductHandler(IProductService service)
    : IRequestHandler<CreateProductCommand, ProductResponse>
{
    public Task<ProductResponse> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken
    ) => service.CreateAsync(command.Request, cancellationToken);
}

internal sealed class UpdateProductHandler(IProductService service)
    : IRequestHandler<UpdateProductCommand, ProductResponse?>
{
    public Task<ProductResponse?> Handle(
        UpdateProductCommand command,
        CancellationToken cancellationToken
    ) => service.UpdateAsync(command.Id, command.Request, cancellationToken);
}

internal sealed class GetProductByIdHandler(IProductService service)
    : IRequestHandler<GetProductByIdQuery, ProductResponse?>
{
    public Task<ProductResponse?> Handle(
        GetProductByIdQuery query,
        CancellationToken cancellationToken
    ) => service.GetAsync(query.Id, cancellationToken);
}

internal sealed class GetProductsHandler(IProductService service)
    : IRequestHandler<GetProductsQuery, IReadOnlyList<ProductResponse>>
{
    public Task<IReadOnlyList<ProductResponse>> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken
    ) => service.GetAllAsync(cancellationToken);
}

internal sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Request.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Request.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Request.StockQuantity).GreaterThanOrEqualTo(0);
    }
}

internal sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Request.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Request.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Request.StockQuantity).GreaterThanOrEqualTo(0);
    }
}
