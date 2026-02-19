using InventoryService.Application.Abstractions;
using InventoryService.Application.Contracts;
using MediatR;

namespace InventoryService.Application.Products.Queries;

public  record GetProductByIdQuery(Guid Id) : IRequest<ProductDto?>;

public  class GetProductByIdHandler(IProductRepository repo) : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken ct)
    {
        var p = await repo.GetAsync(request.Id, ct);





        return p is null ? null : new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version);
    }
}
