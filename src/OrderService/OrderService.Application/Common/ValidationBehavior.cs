using FluentValidation;
using MediatR;

namespace OrderService.Application.Common;
//MediatR pipeline behavior:  Runs FluentValidation validators before handler executes   Throws ValidationException if invalid

public  class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any()) return await next();




        var ctx = new ValidationContext<TRequest>(request);




        var failures = (await Task.WhenAll(validators.Select(v => v.ValidateAsync(ctx, ct))))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count == 0) return await next();

        throw new ValidationException("Validation failed.", failures);
    }
}
