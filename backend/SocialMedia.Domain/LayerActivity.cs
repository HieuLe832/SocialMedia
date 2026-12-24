using System.Diagnostics;

namespace SocialMedia.Domain;

internal static class LayerActivity
{
    private static readonly ActivitySource Source = new("Mach.Domain");

    public static Activity? Start(string operation) => Source.StartActivity(operation);
}
