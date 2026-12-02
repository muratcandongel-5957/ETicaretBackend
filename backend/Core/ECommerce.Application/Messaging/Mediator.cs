namespace ECommerce.Application.Messaging;

public interface IRequest<TResponse> { }
public interface IQuery<TResponse> : IRequest<TResponse> { }
public interface ICommand<TResponse> : IRequest<TResponse> { }
public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
public interface IMediator
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
