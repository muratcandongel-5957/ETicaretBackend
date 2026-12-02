using ECommerce.Application.Messaging;
namespace ECommerce.Api.Identity;
public sealed record RefreshSessionCommand(string Token) : ICommand<AuthResult>;
public sealed class RefreshSessionHandler(RefreshTokenService sessions) : IRequestHandler<RefreshSessionCommand, AuthResult>
{
    public Task<AuthResult> Handle(RefreshSessionCommand request, CancellationToken ct) => sessions.RotateAsync(request.Token, ct);
}
public sealed record LogoutCommand(string? Token) : ICommand<bool>;
public sealed class LogoutHandler(RefreshTokenService sessions) : IRequestHandler<LogoutCommand, bool>
{
    public async Task<bool> Handle(LogoutCommand request, CancellationToken ct)
    {
        await sessions.RevokeAsync(request.Token, ct);
        return true;
    }
}
