using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Application.Common;
using OrderService.Application.Contracts;
using OrderService.Application.Orders.Mapping;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Queries;

public  record SearchOrdersQuery(
    string? CustomerId,
    OrderStatus? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page = 1,
    int PageSize = 20,
    bool IncludeAllCustomers = false
) : IRequest<PagedResult<OrderDto>>;

public  class SearchOrdersHandler(IOrderRepository repo) : IRequestHandler<SearchOrdersQuery, PagedResult<OrderDto>>
{
    public async Task<PagedResult<OrderDto>> Handle(SearchOrdersQuery request, CancellationToken ct)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var size = request.PageSize is < 1 or > 200 ? 20 : request.PageSize;

        var q = repo.Query().AsNoTracking();

        if (!request.IncludeAllCustomers)
        {
            if (string.IsNullOrWhiteSpace(request.CustomerId))
                return new PagedResult<OrderDto>([], page, size, 0);




            q = q.Where(o => o.CustomerId == request.CustomerId);
        }

        if (request.Status is not null)
            q = q.Where(o => o.Status == request.Status.Value);




        if (request.From is not null)
            q = q.Where(o => o.CreatedAt >= request.From.Value);




        if (request.To is not null)
            q = q.Where(o => o.CreatedAt <= request.To.Value);

        q = q.OrderByDescending(o => o.CreatedAt);

        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * size).Take(size)
            .Select(o => o.ToDto())
            .ToListAsync(ct);




        return new PagedResult<OrderDto>(items, page, size, total);
    }
}
