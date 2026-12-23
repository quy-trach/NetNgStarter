using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record LoginCommand(string Username, string Password)
    : IRequest<LoginResponse?>;

public sealed class LoginHandler(
    IAccountAuthenticationStore accountStore,
    IPasswordHashService passwordHashService,
    IAccessTokenService accessTokenService)
    : IRequestHandler<LoginCommand, LoginResponse?>
{
    public async Task<LoginResponse?> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var account = await accountStore.FindLoginUserAsync(
            request.Username.Trim(),
            cancellationToken);

        if (account is null ||
            !account.IsActive ||
            !passwordHashService.Verify(account.PasswordHash, request.Password))
        {
            return null;
        }

        var token = accessTokenService.Create(
            account.AppUserId,
            account.Username,
            account.DisplayName);

        return new LoginResponse(
            token.AccessToken,
            token.ExpiresAtUtc,
            account.Username,
            account.DisplayName);
    }
}
