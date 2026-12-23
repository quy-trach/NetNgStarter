namespace NetNgStarter.Api.Endpoints.Authentication;

public sealed class AuthenticationGroup : Group
{
    public AuthenticationGroup()
    {
        Configure("api/auth", ep =>
        {
            ep.Description(b => b.WithTags("00. Authentication"));
        });
    }
}
