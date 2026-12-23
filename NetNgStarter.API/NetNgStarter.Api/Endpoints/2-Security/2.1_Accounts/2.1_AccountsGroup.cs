namespace NetNgStarter.Api.Endpoints.Security.Accounts;

public sealed class AccountsGroup : Group
{
    public AccountsGroup()
    {
        Configure("api/2.1/accounts", ep =>
        {
            ep.Description(b => b.WithTags("02. Security - 2.1 Accounts"));
        });
    }
}
