using System.Reflection;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FinanceApp.BuildingBlocks.Infrastructure.Pipeline;

internal sealed class Sender(
    IServiceProvider services,
    IAccessScopeProvider scopes,
    ICurrentUser user,
    ICorrelationId correlation,
    ILogger<Sender> log) : ISender
{
    public async Task<Result<TResult>> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
        var commandType = command.GetType();
        var slice = SliceName(commandType);
        var module = ModuleName(commandType);
        log.LogInformation(
            "UseCaseStarted Module={Module} Slice={Slice} CorrelationId={CorrelationId} UserId={UserId}",
            module,
            slice,
            correlation.Current,
            user.Id.Value);

        var scope = await scopes.CurrentAsync(cancellationToken);
        var required = commandType.GetCustomAttribute<RequiresRightAttribute>();
        if (required is not null && !scope.Has(required.Right))
        {
            return Fail<TResult>(module, slice, new Error($"{slice}.Forbidden", "You do not have the right for this action."));
        }

        var invalid = await ValidateAsync(command, cancellationToken);
        if (invalid is not null)
        {
            return Fail<TResult>(module, slice, invalid);
        }

        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResult));
        var handler = services.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(ICommandHandler<ICommand<TResult>, TResult>.Handle))
            ?? throw new InvalidOperationException($"No Handle method on {handlerType.Name}.");
        var task = (Task<Result<TResult>>)method.Invoke(handler, [command, cancellationToken])!;
        var result = await task.ConfigureAwait(false);
        log.LogInformation(
            "UseCaseCompleted Module={Module} Slice={Slice} CorrelationId={CorrelationId} Result={Result}",
            module,
            slice,
            correlation.Current,
            result.IsSuccess ? "Ok" : result.Error.Code);
        return result;
    }

    public async Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken)
    {
        var queryType = query.GetType();
        var slice = SliceName(queryType);
        var scope = await scopes.CurrentAsync(cancellationToken);
        var required = queryType.GetCustomAttribute<RequiresRightAttribute>();
        if (required is not null && !scope.Has(required.Right))
        {
            throw new UnauthorizedAccessException($"{slice}.Forbidden");
        }

        var invalid = await ValidateAsync(query, cancellationToken);
        if (invalid is not null)
        {
            throw new InvalidOperationException(invalid.Message);
        }

        var handlerType = typeof(IScopedQueryHandler<,>).MakeGenericType(queryType, typeof(TResult));
        var handler = services.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(IScopedQueryHandler<IQuery<TResult>, TResult>.Handle))
            ?? throw new InvalidOperationException($"No Handle method on {handlerType.Name}.");
        var pending = (Task<TResult>)method.Invoke(handler, [query, scope, cancellationToken])!;
        return await pending.ConfigureAwait(false);
    }

    private Result<TResult> Fail<TResult>(string module, string slice, Error error)
    {
        log.LogInformation(
            "UseCaseCompleted Module={Module} Slice={Slice} CorrelationId={CorrelationId} Result={Result}",
            module,
            slice,
            correlation.Current,
            error.Code);
        return Result<TResult>.Fail(error);
    }

    private async Task<Error?> ValidateAsync(object message, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(message.GetType());
        if (services.GetService(validatorType) is not IValidator validator)
        {
            return null;
        }

        var contextType = typeof(ValidationContext<>).MakeGenericType(message.GetType());
        var context = (IValidationContext)Activator.CreateInstance(contextType, message)!;
        var result = await validator.ValidateAsync(context, cancellationToken).ConfigureAwait(false);
        if (result.IsValid)
        {
            return null;
        }

        var text = string.Join(' ', result.Errors.Select(error => error.ErrorMessage));
        return new Error($"{message.GetType().Name}.Invalid", text);
    }

    private static string SliceName(Type type)
    {
        var name = type.Name;
        if (name.EndsWith("Command", StringComparison.Ordinal))
        {
            return name[..^"Command".Length];
        }

        if (name.EndsWith("Query", StringComparison.Ordinal))
        {
            return name[..^"Query".Length];
        }

        return name;
    }

    private static string ModuleName(Type type)
    {
        var parts = type.Namespace?.Split('.') ?? [];
        return parts.Length >= 2 ? parts[1] : "Unknown";
    }
}
