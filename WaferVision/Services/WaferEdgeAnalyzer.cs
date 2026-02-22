using System.IO;
using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

/// <summary>
/// Wafer Edge Crack Detection service based on the KIPS conference paper approach.
/// Divides wafer edge into 25 angular segments and analyzes each for cracks.
/// 
/// Reference: Kim Sungjin, "Wafer Edge Defect Detection Equipment R&D", KIPS Conference
/// Architecture per segment: Conv2d(1→32→64) + Conv2d(64→128→256) + FC → Sigmoid
/// </summary>
public class WaferEdgeAnalyzer
{
    private const int SegmentCount = 25;
    private const double DegreesPerSegment = 360.0 / SegmentCount; // 14.4°
    private const double EdgeWidthRatio = 0.08; // Edge ring is ~8% of radius

    // Model input sizes per segment (from paper: varies per segment, e.g., 500x195, 500x190, etc.)
    private static readonly (int Width, int Height)[] SegmentInputSizes = GenerateSegmentSizes();

    private static (int Width, int Height)[] GenerateSegmentSizes()
    {
        var sizes = new (int, int)[SegmentCount];
        // Paper uses slightly different heights per segment due to polar unwrapping geometry
        var baseWidth = 500;
        var baseHeights = new[] {
            195, 190, 192, 188, 195, 190, 193, 187, 195, 191,
            189, 194, 190, 188, 195, 192, 190, 187, 193, 195,
            190, 188, 192, 194, 191
        };
        for (int i = 0; i < SegmentCount; i++)
            sizes[i] = (baseWidth, baseHeights[i]);
        return sizes;
    }

    /// <summary>
    /// Analyze a wafer image for edge cracks using the 25-segment approach.
    /// </summary>
    public EdgeAnalysisResult Analyze(Mat waferImage)
    {
        var result = new EdgeAnalysisResult();

        // Step 1: Detect wafer circle (Hough circle or fallback to image center)
        DetectWaferCircle(waferImage, out int cx, out int cy, out int radius);
        result.CenterX = cx;
        result.CenterY = cy;
        result.Radius = radius;
        result.InnerRadius = (int)(radius * (1.0 - EdgeWidthRatio));

        // Step 2: Extract edge ring
        using var gray = new Mat();
        if (waferImage.Channels() > 1)
            Cv2.CvtColor(waferImage, gray, ColorConversionCodes.BGR2GRAY);
        else
            waferImage.CopyTo(gray);

        // Step 3: Analyze each of the 25 segments
        for (int i = 0; i < SegmentCount; i++)
        {
            var segResult = AnalyzeSegment(gray, cx, cy, radius, result.InnerRadius, i);
            result.Segments.Add(segResult);
        }

        return result;
    }

    private void DetectWaferCircle(Mat image, out int cx, out int cy, out int radius)
    {
        using var gray = new Mat();
        if (image.Channels() > 1)
            Cv2.CvtColor(image, gray, ColorConversionCodes.BGR2GRAY);
        else
            image.CopyTo(gray);

        using var blurred = new Mat();
        Cv2.GaussianBlur(gray, blurred, new Size(9, 9), 2);

        // Try Hough circle detection
        var circles = Cv2.HoughCircles(
            blurred,
            HoughModes.Gradient,
            dp: 1.2,
            minDist: Math.Min(image.Width, image.Height) / 2.0,
            param1: 100,
            param2: 50,
            minRadius: Math.Min(image.Width, image.Height) / 4,
            maxRadius: Math.Min(image.Width, image.Height) / 2
        );

        if (circles.Length > 0)
        {
            // Pick the largest circle
            var best = circles.OrderByDescending(c => c.Radius).First();
            cx = (int)best.Center.X;
            cy = (int)best.Center.Y;
            radius = (int)best.Radius;
        }
        else
        {
            // Fallback: assume centered wafer
            cx = image.Width / 2;
            cy = image.Height / 2;
            radius = Math.Min(image.Width, image.Height) / 2 - 20;
        }
    }

    private EdgeSegmentResult AnalyzeSegment(Mat gray, int cx, int cy, int outerR, int innerR, int segIndex)
    {
        double startAngle = segIndex * DegreesPerSegment;
        double endAngle = startAngle + DegreesPerSegment;
        var inputSize = SegmentInputSizes[segIndex];

        var result = new EdgeSegmentResult
        {
            SegmentIndex = segIndex,
            StartAngle = startAngle,
            EndAngle = endAngle,
            ModelInputWidth = inputSize.Width,
            ModelInputHeight = inputSize.Height
        };

        // Extract segment ROI using polar coordinates
        using var segmentImage = ExtractSegmentImage(gray, cx, cy, outerR, innerR, startAngle, endAngle);

        if (segmentImage.Empty())
        {
            result.HasDefect = false;
            result.Confidence = 0;
            return result;
        }

        // Resize to model input size
        using var resized = new Mat();
        Cv2.Resize(segmentImage, resized, new Size(inputSize.Width, inputSize.Height));

        // Try ONNX inference first, fallback to OpenCV-based analysis
        bool useOnnx = TryOnnxInference(resized, segIndex, out double onnxConf);
        if (useOnnx)
        {
            result.HasDefect = onnxConf > 0.5;
            result.Confidence = onnxConf;
        }
        else
        {
            // OpenCV fallback: edge detection + anomaly scoring
            var (hasDefect, confidence) = OpenCvFallbackDetection(resized);
            result.HasDefect = hasDefect;
            result.Confidence = confidence;
        }

        return result;
    }

    private Mat ExtractSegmentImage(Mat gray, int cx, int cy, int outerR, int innerR,
        double startAngleDeg, double endAngleDeg)
    {
        // Create mask for this angular segment of the edge ring
        using var mask = Mat.Zeros(gray.Height, gray.Width, MatType.CV_8UC1).ToMat();
        var center = new Point(cx, cy);

        // Draw filled arc for outer circle
        Cv2.Ellipse(mask, center, new Size(outerR, outerR), 0, startAngleDeg, endAngleDeg,
            Scalar.White, -1, LineTypes.AntiAlias);

        // Subtract inner circle to leave only the ring
        Cv2.Ellipse(mask, center, new Size(innerR, innerR), 0, startAngleDeg, endAngleDeg,
            Scalar.Black, -1, LineTypes.AntiAlias);

        // Apply mask
        using var masked = new Mat();
        Cv2.BitwiseAnd(gray, mask, masked);

        // Get bounding rect of the segment
        Cv2.FindContours(mask, out var contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        if (contours.Length == 0)
            return new Mat();

        // Merge all contour points to get overall bounding box
        var allPoints = contours.SelectMany(c => c).ToArray();
        var bbox = Cv2.BoundingRect(allPoints);

        // Clamp to image bounds
        bbox.X = Math.Max(0, bbox.X);
        bbox.Y = Math.Max(0, bbox.Y);
        bbox.Width = Math.Min(bbox.Width, gray.Width - bbox.X);
        bbox.Height = Math.Min(bbox.Height, gray.Height - bbox.Y);

        if (bbox.Width <= 0 || bbox.Height <= 0)
            return new Mat();

        return new Mat(masked, bbox).Clone();
    }

    private bool TryOnnxInference(Mat segmentImage, int segIndex, out double confidence)
    {
        confidence = 0;
        // Look for ONNX model file: Models/edge_model_{segIndex+1}.onnx
        string modelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", $"edge_model_{segIndex + 1}.onnx");
        if (!File.Exists(modelPath))
            return false;

        try
        {
            using var session = new Microsoft.ML.OnnxRuntime.InferenceSession(modelPath);

            // Normalize to [0,1] float tensor: 1 x 1 x H x W (grayscale)
            int h = segmentImage.Height;
            int w = segmentImage.Width;
            var inputData = new float[1 * 1 * h * w];
            for (int row = 0; row < h; row++)
            {
                for (int col = 0; col < w; col++)
                {
                    inputData[row * w + col] = segmentImage.At<byte>(row, col) / 255.0f;
                }
            }

            var inputTensor = new Microsoft.ML.OnnxRuntime.Tensors.DenseTensor<float>(
                inputData, new[] { 1, 1, h, w });

            var inputName = session.InputMetadata.Keys.First();
            var inputs = new List<Microsoft.ML.OnnxRuntime.NamedOnnxValue>
            {
                Microsoft.ML.OnnxRuntime.NamedOnnxValue.CreateFromTensor(inputName, inputTensor)
            };

            using var results = session.Run(inputs);
            var output = results.First().AsEnumerable<float>().First();

            // Sigmoid output: probability of defect
            confidence = 1.0 / (1.0 + Math.Exp(-output));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private (bool HasDefect, double Confidence) OpenCvFallbackDetection(Mat segmentImage)
    {
        // Edge-based anomaly detection as CNN fallback
        using var edges = new Mat();
        Cv2.Canny(segmentImage, edges, 50, 150);

        // Morphological operations to connect crack-like features
        using var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(3, 3));
        using var dilated = new Mat();
        Cv2.Dilate(edges, dilated, kernel, iterations: 1);

        // Count edge pixels as anomaly score
        int totalPixels = segmentImage.Width * segmentImage.Height;
        int edgePixels = Cv2.CountNonZero(dilated);
        double edgeRatio = (double)edgePixels / Math.Max(totalPixels, 1);

        // Also check for dark line features (cracks appear as dark lines)
        using var binary = new Mat();
        Cv2.Threshold(segmentImage, binary, 80, 255, ThresholdTypes.BinaryInv);

        // Mask only the non-zero region (actual segment area)
        using var segMask = new Mat();
        Cv2.Threshold(segmentImage, segMask, 1, 255, ThresholdTypes.Binary);
        int segArea = Cv2.CountNonZero(segMask);
        if (segArea == 0)
            return (false, 0.0);

        using var maskedBinary = new Mat();
        Cv2.BitwiseAnd(binary, segMask, maskedBinary);
        int darkPixels = Cv2.CountNonZero(maskedBinary);
        double darkRatio = (double)darkPixels / segArea;

        // Combined score
        double anomalyScore = edgeRatio * 0.4 + darkRatio * 0.6;

        // Threshold for defect classification
        bool hasDefect = anomalyScore > 0.08;
        double confidence = Math.Clamp(anomalyScore * 5.0, 0.0, 0.99);

        if (!hasDefect)
            confidence = Math.Clamp(1.0 - anomalyScore * 3.0, 0.5, 0.95);

        return (hasDefect, confidence);
    }

    /// <summary>
    /// Draw the 25-segment overlay on a wafer image.
    /// Defective segments are shown in red, clean segments in green.
    /// </summary>
    public Mat DrawOverlay(Mat waferImage, EdgeAnalysisResult result)
    {
        var overlay = waferImage.Clone();
        var center = new Point(result.CenterX, result.CenterY);

        // Draw edge ring boundary
        Cv2.Circle(overlay, center, result.Radius, new Scalar(100, 100, 100), 1, LineTypes.AntiAlias);
        Cv2.Circle(overlay, center, result.InnerRadius, new Scalar(100, 100, 100), 1, LineTypes.AntiAlias);

        foreach (var seg in result.Segments)
        {
            // Color: red for defective, green for clean
            Scalar color = seg.HasDefect
                ? new Scalar(0, 0, 255)   // Red (BGR)
                : new Scalar(0, 180, 0);  // Green (BGR)

            int thickness = seg.HasDefect ? 3 : 1;

            // Draw segment arc on outer ring
            Cv2.Ellipse(overlay, center, new Size(result.Radius, result.Radius),
                0, seg.StartAngle, seg.EndAngle, color, thickness, LineTypes.AntiAlias);

            // Fill the segment area with semi-transparent color for defective segments
            if (seg.HasDefect)
            {
                using var segMask = Mat.Zeros(overlay.Height, overlay.Width, MatType.CV_8UC1).ToMat();
                Cv2.Ellipse(segMask, center, new Size(result.Radius, result.Radius),
                    0, seg.StartAngle, seg.EndAngle, Scalar.White, -1, LineTypes.AntiAlias);
                Cv2.Ellipse(segMask, center, new Size(result.InnerRadius, result.InnerRadius),
                    0, seg.StartAngle, seg.EndAngle, Scalar.Black, -1, LineTypes.AntiAlias);

                using var redOverlay = new Mat(overlay.Size(), overlay.Type(), new Scalar(0, 0, 200));
                using var blended = new Mat();
                Cv2.AddWeighted(overlay, 0.7, redOverlay, 0.3, 0, blended);
                blended.CopyTo(overlay, segMask);
            }

            // Draw segment divider lines
            double angleRad = seg.StartAngle * Math.PI / 180.0;
            var outerPt = new Point(
                center.X + (int)(result.Radius * Math.Cos(angleRad)),
                center.Y + (int)(result.Radius * Math.Sin(angleRad)));
            var innerPt = new Point(
                center.X + (int)(result.InnerRadius * Math.Cos(angleRad)),
                center.Y + (int)(result.InnerRadius * Math.Sin(angleRad)));
            Cv2.Line(overlay, innerPt, outerPt, new Scalar(120, 120, 120), 1, LineTypes.AntiAlias);

            // Label segment number at midpoint
            double midAngle = (seg.StartAngle + seg.EndAngle) / 2.0 * Math.PI / 180.0;
            int labelR = (result.Radius + result.InnerRadius) / 2;
            var labelPt = new Point(
                center.X + (int)(labelR * Math.Cos(midAngle)) - 5,
                center.Y + (int)(labelR * Math.Sin(midAngle)) + 3);
            Cv2.PutText(overlay, $"{seg.SegmentIndex + 1}", labelPt,
                HersheyFonts.HersheySimplex, 0.3, new Scalar(200, 200, 200), 1);
        }

        // Summary text
        string summary = $"Edge Analysis: {result.DefectiveSegments}/{result.TotalSegments} defective segments";
        Cv2.PutText(overlay, summary, new Point(10, overlay.Height - 15),
            HersheyFonts.HersheySimplex, 0.5, new Scalar(255, 255, 255), 1);

        return overlay;
    }
}
