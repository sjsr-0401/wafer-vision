using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using WaferVision.Services;
using WaferVision.ViewModels;
using WaferVision.Views;

namespace WaferVision;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IImageService, ImageService>();
        services.AddSingleton<IDetectionService, DetectionService>();
        services.AddSingleton<SyntheticDataGenerator>();
        services.AddSingleton<WaferEdgeAnalyzer>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }
}
