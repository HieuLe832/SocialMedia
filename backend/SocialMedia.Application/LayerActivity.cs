using System.Diagnostics;

namespace SocialMedia.Application;

internal static class LayerActivity
{
    private static readonly ActivitySource Source = new("Mach.Application");

    public static Activity? Start(string operation) => Source.StartActivity(operation);
}
