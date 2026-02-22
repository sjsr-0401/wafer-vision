using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenCvSharp;
using WaferVision.Converters;
using WaferVision.Models;
using WaferVision.Services;

namespace WaferVision.ViewModels;

public partial class EdgeAnalysisViewModel : ObservableObject
{
    private readonly IImageService _imageService;
    private readonly WaferEdgeAnalyzer _edgeAnalyzer;
    private readonly SyntheticDataGenerator _generator;
    private readonly MainViewModel _mainViewModel;
    private WaferImage? _currentWaferImage;
    private EdgeAnalysisResult? _lastResult;

    [ObservableProperty]
    private ImageSource? _displayImage;

    [ObservableProperty]
    private bool _hasImage;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private string _imageInfo = "No image loaded";

    [ObservableProperty]
    private string _analysisStatus = "Load or generate a wafer image to begin edge analysis.";

    [ObservableProperty]
    private int _defectiveSegments;

    [ObservableProperty]
    private int _totalSegments = 25;

    public ObservableCollection<EdgeSegmentResult> SegmentResults { get; } = [];

    public EdgeAnalysisViewModel(IImageService imageService, WaferEdgeAnalyzer edgeAnalyzer,
        SyntheticDataGenerator generator, MainViewModel mainViewModel)
    {
        _imageService = imageService;
        _edgeAnalyzer = edgeAnalyzer;
        _generator = generator;
        _mainViewModel = mainViewModel;
    }

    public void LoadFromFile(string filePath)
    {
        try
        {
            _currentWaferImage?.Dispose();
            _currentWaferImage = _imageService.LoadImage(filePath);
            UpdateDisplay();
            _mainViewModel.StatusMessage = $"Edge Analysis: Loaded {filePath}";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Error: {ex.Message}";
        }
    }

    [RelayCommand]
    private void GenerateSample()
    {
        IsProcessing = true;
        try
        {
            _currentWaferImage?.Dispose();
            _currentWaferImage = _generator.GenerateWithEdgeCracks();
            UpdateDisplay();
            _mainViewModel.StatusMessage = "Edge Analysis: Synthetic wafer with edge cracks generated";
            RunEdgeAnalysis();
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private void RunEdgeAnalysis()
    {
        if (_currentWaferImage == null) return;

        IsProcessing = true;
        try
        {
            _lastResult = _edgeAnalyzer.Analyze(_currentWaferImage.Mat);

            SegmentResults.Clear();
            foreach (var seg in _lastResult.Segments)
                SegmentResults.Add(seg);

            DefectiveSegments = _lastResult.DefectiveSegments;

            // Draw overlay
            using var overlay = _edgeAnalyzer.DrawOverlay(_currentWaferImage.Mat, _lastResult);
            DisplayImage = overlay.ToBitmapSource();

            AnalysisStatus = $"Analysis complete: {_lastResult.DefectiveSegments}/{_lastResult.TotalSegments} segments defective " +
                             $"(Avg confidence: {_lastResult.OverallConfidence:P1})";
            _mainViewModel.StatusMessage = $"Edge analysis: {_lastResult.DefectiveSegments} defective segment(s)";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Edge analysis error: {ex.Message}";
            AnalysisStatus = $"Error: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    private void UpdateDisplay()
    {
        if (_currentWaferImage == null) return;
        DisplayImage = _currentWaferImage.Mat.ToBitmapSource();
        HasImage = true;
        ImageInfo = $"{_currentWaferImage.Width} × {_currentWaferImage.Height} px";
        SegmentResults.Clear();
        DefectiveSegments = 0;
        AnalysisStatus = "Image loaded. Click 'Run Edge Analysis' to detect edge cracks.";
    }
}
