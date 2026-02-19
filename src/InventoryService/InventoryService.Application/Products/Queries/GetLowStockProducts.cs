using InventoryService.Application.Abstractions;
using InventoryService.Application.Contracts;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Application.Products.Queries;

public  record GetLowStockProductsQuery(int Threshold = 10) : IRequest<IReadOnlyList<ProductDto>>;

public  class GetLowStockProductsHandler(IProductRepository repo) :
    IRequestHandler<GetLowStockProductsQuery, IReadOnlyList<ProductDto>>
{
    public async Task<IReadOnlyList<ProductDto>> Handle(GetLowStockProductsQuery request, CancellationToken ct)
    {




        var threshold = request.Threshold < 0 ? 0 : request.Threshold;

        return await repo.Query()
            .AsNoTracking()
            .Where(p => p.Quantity < threshold)
            .OrderBy(p => p.Quantity)
            .ThenBy(p => p.Name)
            .Select(p => new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version))
            .ToListAsync(ct);
    }
}
