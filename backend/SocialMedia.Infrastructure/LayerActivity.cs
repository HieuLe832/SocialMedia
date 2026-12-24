using System.Diagnostics;

namespace SocialMedia.Infrastructure;

internal static class LayerActivity
{
    private static readonly ActivitySource Source = new("Mach.Infrastructure");

    public static Activity? Start(string operation) => Source.StartActivity(operation);
}
