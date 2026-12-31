using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.SharedKernel;

namespace SpendBear.Infrastructure.Core.Events;

public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;

    public DomainEventDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task DispatchAsync<TDomainEvent>(TDomainEvent domainEvent, CancellationToken cancellationToken = default)
        where TDomainEvent : IDomainEvent
    {
        using var scope = _serviceProvider.CreateScope();

        // Use the runtime type to resolve handlers, since domainEvent may be
        // typed as IDomainEvent at compile time but be a concrete event at runtime.
        var eventType = domainEvent.GetType();
        var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);
        var handlers = scope.ServiceProvider.GetServices(handlerType);

        // One failing handler must not keep the others from running
        var errors = new List<Exception>();

        foreach (var handler in handlers)
        {
            try
            {
                var method = handlerType.GetMethod("Handle")!;
                await (Task)method.Invoke(handler, [domainEvent, cancellationToken])!;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count == 1)
            ExceptionDispatchInfo.Throw(errors[0]);
        if (errors.Count > 1)
            throw new AggregateException(errors);
    }
}
