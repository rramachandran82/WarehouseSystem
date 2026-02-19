using FluentValidation;
using InventoryService.Application.Abstractions;
using InventoryService.Application.Contracts;
using MediatR;

namespace InventoryService.Application.Products.Commands;

public  record UpdateProductCommand(Guid Id, UpdateProductRequest Request) : IRequest<ProductDto?>;

public  class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.Category).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Request.Price).GreaterThanOrEqualTo(0);
    }
}

public  class UpdateProductHandler(IProductRepository repo) : IRequestHandler<UpdateProductCommand, ProductDto?>
{
    public async Task<ProductDto?> Handle(UpdateProductCommand request, CancellationToken ct)
    {
        var p = await repo.GetAsync(request.Id, ct);
        if (p is null) return null;

        p.Update(request.Request.Name, request.Request.Category, request.Request.Price);



        await repo.UpdateAsync(p, ct);
        
        
        
        
        await repo.SaveChangesAsync(ct);

        return new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version);
    }
}
