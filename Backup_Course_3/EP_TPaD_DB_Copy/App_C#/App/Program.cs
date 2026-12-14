namespace LP_PopovD_App
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            try
            {
                if (args.Length > 0)
                {
                    try
                    {
                        if (args.Length is < 2 or > 3)
                            throw new ArgumentException("Экспорт: --export-all папка [ширина] или --export-entry|--export-login|--export-registration|--export-menu файл.png [ширина].");
                        if(args[0]=="--benchmark-login"||args[0]=="--benchmark-prepared-login")
                        {
                            int benchmarkWidth=args.Length==3?int.Parse(args[2]):1920;
                            if(args[0]=="--benchmark-prepared-login")LoginRenderBenchmark.RunPrepared(args[1],benchmarkWidth);
                            else LoginRenderBenchmark.Run(args[1],benchmarkWidth);
                            return 0;
                        }
                        int width = args.Length == 3 ? int.Parse(args[2]) : SceneExport.Width32K;
                        if (args[0] == "--export-all") SceneExport.SaveAll(args[1], width);
                        else if (SceneExport.TryGetScreen(args[0], out AppScreen screen)) SceneExport.Save(args[1], screen, width);
                        else throw new ArgumentException("Неизвестная команда экспорта.");
                        return 0;
                    }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine($"Не удалось экспортировать экран: {error.Message}");
                        return 1;
                    }
                }
                Application.Run(new Form1());
                return 0;
            }
            finally
            {
                SceneSurfaceCache.DisposeRendererResources();
            }
        }
    }
}
