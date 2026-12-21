using MediatR;
using Microsoft.AspNetCore.Mvc;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Products;

namespace MiniOrderManagement.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(
        CreateProductRequest request,
        CancellationToken cancellationToken
    )
    {
        var product = await sender.Send(new CreateProductCommand(request), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    [HttpGet]
    public Task<IReadOnlyList<ProductResponse>> All(CancellationToken cancellationToken) =>
        sender.Send(new GetProductsQuery(), cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> Get(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var product = await sender.Send(new GetProductByIdQuery(id), cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> Update(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken
    )
    {
        var product = await sender.Send(new UpdateProductCommand(id, request), cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }
}
