using FluentValidation;
using MediatR;

namespace Employees.Application.Common.Behaviors;

// The checkpoint: runs before EVERY handler.
// It checks the paper with its validators. Broken rules -> stop. All OK -> go to the handler.
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // 1. No validators for this paper? Let it pass.
        if (!validators.Any())
        {
            return await next();
        }

        // 2. Run all the validators on the paper.
        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        // 3. Collect the broken rules.
        var errors = results
            .SelectMany(r => r.Errors)
            .Where(e => e is not null)
            .ToList();

        // 4. Any broken rule? Stop. The handler never runs.
        if (errors.Count != 0)
            throw new ValidationException(errors);

        // 5. All OK: go to the handler.
        return await next();
    }
}
