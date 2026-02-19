using FluentValidation;
using InventoryService.Application.Abstractions;
using InventoryService.Application.Contracts;
using InventoryService.Domain.Entities;
using MediatR;

namespace InventoryService.Application.Products.Commands;

public  record CreateProductCommand(CreateProductRequest Request) : IRequest<ProductDto>;

public  class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Request.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Request.Category).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Request.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Request.Quantity).GreaterThanOrEqualTo(0);
    }
}

public  class CreateProductHandler(IProductRepository repo) : IRequestHandler<CreateProductCommand, ProductDto>
{



    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken ct)
    {

        var p = new Product(request.Request.Name, request.Request.Category, request.Request.Price, request.Request.Quantity);
        await repo.AddAsync(p, ct);





        await repo.SaveChangesAsync(ct);

        return new ProductDto(p.Id, p.Name, p.Category, p.Price, p.Quantity, p.Version);
    }
}
