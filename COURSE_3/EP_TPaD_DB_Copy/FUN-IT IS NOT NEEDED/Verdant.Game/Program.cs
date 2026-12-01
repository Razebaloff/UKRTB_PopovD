namespace Verdant.Game;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        using var window = new GameWindow();
        if (args.Contains("--render-check", StringComparer.Ordinal))
        {
            window.ValidateRendering(args.Contains("--full-32k", StringComparer.Ordinal));
            return 0;
        }
        Application.Run(window);
        return 0;
    }
}
