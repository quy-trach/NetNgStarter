namespace NetNgStarter.Application.Common.Utilities;

public static class AppPath
{
    public static string Template(params string[] segments)
        => Path.Combine([AppContext.BaseDirectory, "Resources", "Template", .. segments]);

    public static string Uploaded(params string[] segments)
        => Path.Combine([AppContext.BaseDirectory, "wwwroot", "uploads", .. segments]);
}
