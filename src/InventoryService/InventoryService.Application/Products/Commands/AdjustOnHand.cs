
using FluentValidation;
using InventoryService.Application.Abstractions;
using InventoryService.Application.Contracts;
using MediatR;

namespace InventoryService.Application.Products.Commands;

public  record AdjustQuantityCommand(Guid Id, int AdjustedStockQuantityChange) : IRequest<ProductDto?>;

public  class AdjustQuantityValidator : AbstractValidator<AdjustQuantityCommand>
{
    public AdjustQuantityValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        
        // AdjustedStockQuantityChange can be + or - (negative means deduct stock). Domain rule conndition is stock should not be below zero.
    }
}

public  class AdjustQuantityHandler(IProductRepository repo) : IRequestHandler<AdjustQuantityCommand, ProductDto?>
{
    public async Task<ProductDto?> Handle(AdjustQuantityCommand request, CancellationToken ct)
    {
        var p = await repo.GetAsync(request.Id, ct);
        if (p is null) return null;

        p.AdjustQuantity(request.AdjustedStockQuantityChange);
        // above one throws if would go below 0



        await repo.UpdateAsync(p, ct);





        await repo.SaveChangesAsync(ct);

        return new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version);
    }
}