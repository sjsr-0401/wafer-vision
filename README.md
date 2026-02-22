# WaferVision — Wafer Defect Detection Desktop Application

![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)
![WPF](https://img.shields.io/badge/UI-WPF-blue)
![OpenCV](https://img.shields.io/badge/Vision-OpenCvSharp4-green)
![License](https://img.shields.io/badge/License-MIT-yellow)

**WaferVision** is a desktop application for semiconductor wafer defect detection and analysis. It combines classical computer vision techniques with an extensible AI inference pipeline to identify and classify surface defects on silicon wafers.

![Screenshot Placeholder](docs/screenshot_main.png)
*Main interface with defect overlay and detection results*

## Features

- **Real-time Defect Detection** — OpenCV-based contour analysis with morphological classification
- **5 Defect Types** — Scratch, Particle, Crack, Stain, Edge
- **Synthetic Data Generator** — Built-in wafer image generator for demo and testing
- **Statistical Dashboard** — Pie charts and bar charts powered by LiveCharts2
- **ONNX Runtime Ready** — Extensible for custom ML model inference
- **Dark Industrial Theme** — Professional UI designed for manufacturing environments

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 (WPF requirement)

### Build & Run

```bash
git clone <repository-url>
cd wafer-defect-detector
dotnet restore
dotnet build
dotnet run --project WaferVision
```

### Quick Demo

1. Launch the application
2. Click **▶ Generate Sample** to create a synthetic wafer image
3. Defects are automatically detected and highlighted with bounding boxes
4. Switch to **📊 Statistics** view for defect distribution charts

## Architecture

```
WaferVision/
├── Models/          # Data models (DefectType, DefectResult, WaferImage)
├── Services/        # Business logic (ImageService, DetectionService, SyntheticDataGenerator)
├── ViewModels/      # MVVM ViewModels (MainViewModel, ImageViewerViewModel, StatisticsViewModel)
├── Views/           # WPF Views (MainWindow, ImageViewerView, StatisticsView)
├── Themes/          # Dark theme resource dictionary
└── Converters/      # WPF value converters
```

### Detection Pipeline

1. **Preprocessing** — Grayscale conversion → Gaussian blur → Binary threshold
2. **Segmentation** — Contour detection with circular wafer mask
3. **Classification** — Shape-based feature analysis (aspect ratio, circularity, extent, area)
4. **Confidence Scoring** — Heuristic confidence based on feature match quality

### Extending with ONNX Models

Place your trained ONNX model in the project directory and update `DetectionService.cs` to load and run inference via `Microsoft.ML.OnnxRuntime`. The OpenCV fallback ensures the application always works without a model file.

## Tech Stack

| Component | Technology |
|-----------|-----------|
| Framework | .NET 8, C# 12 |
| UI | WPF |
| MVVM | CommunityToolkit.Mvvm |
| Computer Vision | OpenCvSharp4 |
| AI Inference | Microsoft.ML.OnnxRuntime |
| Charts | LiveCharts2 (SkiaSharp) |
| DI | Microsoft.Extensions.DependencyInjection |

## Screenshots

| Image Viewer | Statistics |
|---|---|
| ![Viewer](docs/screenshot_viewer.png) | ![Stats](docs/screenshot_stats.png) |

## License

MIT License — see [LICENSE](LICENSE) for details.
