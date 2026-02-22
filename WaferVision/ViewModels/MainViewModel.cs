using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using WaferVision.Services;

namespace WaferVision.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IImageService _imageService;

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    public ImageViewerViewModel ImageViewer { get; }
    public StatisticsViewModel Statistics { get; }
    public EdgeAnalysisViewModel EdgeAnalysis { get; }

    public MainViewModel(IImageService imageService, IDetectionService detectionService,
        SyntheticDataGenerator generator, WaferEdgeAnalyzer edgeAnalyzer)
    {
        _imageService = imageService;
        ImageViewer = new ImageViewerViewModel(imageService, detectionService, generator, this);
        Statistics = new StatisticsViewModel();
        EdgeAnalysis = new EdgeAnalysisViewModel(imageService, edgeAnalyzer, generator, this);
        CurrentView = ImageViewer;
    }

    [RelayCommand]
    private void ShowImageViewer()
    {
        CurrentView = ImageViewer;
    }

    [RelayCommand]
    private void ShowStatistics()
    {
        Statistics.UpdateFromResults(ImageViewer.AllDefectResults);
        CurrentView = Statistics;
    }

    [RelayCommand]
    private void ShowEdgeAnalysis()
    {
        CurrentView = EdgeAnalysis;
    }

    [RelayCommand]
    private void LoadImage()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.tiff;*.tif|All files|*.*",
            Title = "Open Wafer Image"
        };

        if (dialog.ShowDialog() == true)
        {
            ImageViewer.LoadFromFile(dialog.FileName);
            EdgeAnalysis.LoadFromFile(dialog.FileName);
            CurrentView = ImageViewer;
        }
    }
}
