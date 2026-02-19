using InventoryService.Application.Abstractions;
using MediatR;

namespace InventoryService.Application.Products.Commands;

public  record DeleteProductCommand(Guid Id) : IRequest<bool>;

public  class DeleteProductHandler(IProductRepository repo) : IRequestHandler<DeleteProductCommand, bool>
{
    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken ct)
    {
        var p = await repo.GetAsync(request.Id, ct);


        if (p is null) return false;

        await repo.DeleteAsync(p, ct);



        await repo.SaveChangesAsync(ct);
        return true;
    }
}
