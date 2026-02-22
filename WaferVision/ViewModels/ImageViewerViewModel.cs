using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenCvSharp;
using WaferVision.Converters;
using WaferVision.Models;
using WaferVision.Services;

namespace WaferVision.ViewModels;

public partial class ImageViewerViewModel : ObservableObject
{
    private readonly IImageService _imageService;
    private readonly IDetectionService _detectionService;
    private readonly SyntheticDataGenerator _generator;
    private readonly MainViewModel _mainViewModel;
    private WaferImage? _currentWaferImage;

    [ObservableProperty]
    private ImageSource? _displayImage;

    [ObservableProperty]
    private bool _hasImage;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private string _imageInfo = "No image loaded";

    [ObservableProperty]
    private int _defectCount;

    public ObservableCollection<DefectResult> DefectResults { get; } = [];
    public List<DefectResult> AllDefectResults { get; private set; } = [];

    public ImageViewerViewModel(IImageService imageService, IDetectionService detectionService,
        SyntheticDataGenerator generator, MainViewModel mainViewModel)
    {
        _imageService = imageService;
        _detectionService = detectionService;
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
            _mainViewModel.StatusMessage = $"Loaded: {filePath}";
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
            _currentWaferImage = _generator.Generate();
            UpdateDisplay();
            _mainViewModel.StatusMessage = "Synthetic wafer generated";

            // Auto-detect after generation
            RunDetection();
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    private void RunDetection()
    {
        if (_currentWaferImage == null) return;

        IsProcessing = true;
        try
        {
            var results = _detectionService.Detect(_currentWaferImage);
            _currentWaferImage.DefectResults = results;
            AllDefectResults = results;

            DefectResults.Clear();
            foreach (var r in results)
                DefectResults.Add(r);

            DefectCount = results.Count;
            UpdateDisplayWithOverlay();
            _mainViewModel.StatusMessage = $"Detection complete: {results.Count} defect(s) found";
        }
        catch (Exception ex)
        {
            _mainViewModel.StatusMessage = $"Detection error: {ex.Message}";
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
        DefectResults.Clear();
        DefectCount = 0;
    }

    private void UpdateDisplayWithOverlay()
    {
        if (_currentWaferImage == null) return;

        using var overlay = _currentWaferImage.Mat.Clone();
        foreach (var defect in _currentWaferImage.DefectResults)
        {
            var color = GetDefectColor(defect.Type);
            Cv2.Rectangle(overlay, defect.BoundingBox, color, 2);

            var label = $"{defect.Type} {defect.Confidence:P0}";
            var labelPos = new Point(defect.BoundingBox.X, defect.BoundingBox.Y - 5);
            Cv2.PutText(overlay, label, labelPos, HersheyFonts.HersheySimplex, 0.4, color, 1);
        }

        DisplayImage = overlay.ToBitmapSource();
    }

    private static Scalar GetDefectColor(DefectType type) => type switch
    {
        DefectType.Scratch => new Scalar(0, 0, 255),     // Red
        DefectType.Particle => new Scalar(0, 255, 255),  // Yellow
        DefectType.Crack => new Scalar(0, 128, 255),     // Orange
        DefectType.Stain => new Scalar(255, 0, 255),     // Magenta
        DefectType.Edge => new Scalar(255, 255, 0),      // Cyan
        DefectType.EdgeCrack => new Scalar(0, 0, 255),   // Red
        _ => new Scalar(255, 255, 255)
    };
}
