namespace NetNgStarter.Api.Endpoints.Common.Media;

public sealed class MediaGroup : Group
{
    public MediaGroup()
    {
        Configure("api/media", ep =>
        {
            ep.Description(b => b.WithTags("00. Common - Media Management"));
        });
    }
}
