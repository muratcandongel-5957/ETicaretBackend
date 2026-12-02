using ECommerce.Application.Messaging;
namespace ECommerce.Api.Services;

public sealed class Mediator(IServiceProvider services) : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        var handlerType = typeof(IRequestHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
        dynamic handler = services.GetRequiredService(handlerType);
        return (Task<TResponse>)handler.Handle((dynamic)request, cancellationToken);
    }
}
