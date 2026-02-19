using InventoryService.Application.Abstractions;
using InventoryService.Application.Common;
using InventoryService.Application.Contracts;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Application.Products.Queries;

public  record SearchProductsQuery(
    string? Category,
    decimal? MinPrice,
    decimal? MaxPrice,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResult<ProductDto>>;

public  class SearchProductsHandler(IProductRepository repo) : IRequestHandler<SearchProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(SearchProductsQuery request, CancellationToken ct)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;





        var q = repo.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Category))
            q = q.Where(p => p.Category == request.Category.Trim());





        if (request.MinPrice is not null)
            q = q.Where(p => p.Price >= request.MinPrice.Value);






        if (request.MaxPrice is not null)
            q = q.Where(p => p.Price <= request.MaxPrice.Value);

        q = q.OrderBy(p => p.Name);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * size).Take(size)
            .Select(p => new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version))
            .ToListAsync(ct);

        return new PagedResult<ProductDto>(items, page, size, total);
    }
}
