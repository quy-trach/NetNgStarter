namespace NetNgStarter.Api.Endpoints.Security.Functions;

public sealed class FunctionsGroup : Group
{
    public FunctionsGroup()
    {
        Configure("api/2.2/functions", ep =>
        {
            ep.Description(b => b.WithTags("02. Security - 2.2 Functions"));
        });
    }
}
