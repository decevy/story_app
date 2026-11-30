namespace StoryApp.Modules.Identity.IntegrationTests;

/// <summary>Values no other test uses, because tests share one database and don't clean up.</summary>
internal static class Unique
{
    public static string Suffix() => Guid.NewGuid().ToString("N")[..12];

    public static string UserName(string prefix = "writer") => $"{prefix}-{Suffix()}";

    public static string Email() => $"{Suffix()}@example.test";
}
