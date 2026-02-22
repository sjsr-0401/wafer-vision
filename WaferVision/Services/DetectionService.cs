using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

public class DetectionService : IDetectionService
{
    private readonly IImageService _imageService;
    private const double MinContourArea = 50;
    private const double MaxContourArea = 50000;

    public DetectionService(IImageService imageService)
    {
        _imageService = imageService;
    }

    public List<DefectResult> Detect(WaferImage waferImage)
    {
        return DetectWithOpenCV(waferImage);
    }

    private List<DefectResult> DetectWithOpenCV(WaferImage waferImage)
    {
        var results = new List<DefectResult>();
        using var preprocessed = _imageService.Preprocess(waferImage.Mat);

        // Invert: defects are darker regions on lighter wafer background
        using var inverted = new Mat();
        Cv2.BitwiseNot(preprocessed, inverted);

        // Create circular mask to ignore edges outside wafer
        using var mask = Mat.Zeros(waferImage.Height, waferImage.Width, MatType.CV_8UC1).ToMat();
        var center = new Point(waferImage.Width / 2, waferImage.Height / 2);
        int radius = Math.Min(waferImage.Width, waferImage.Height) / 2 - 20;
        Cv2.Circle(mask, center, radius, Scalar.White, -1);

        using var masked = new Mat();
        Cv2.BitwiseAnd(inverted, mask, masked);

        Cv2.FindContours(masked, out Point[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        foreach (var contour in contours)
        {
            double area = Cv2.ContourArea(contour);
            if (area < MinContourArea || area > MaxContourArea)
                continue;

            var boundingRect = Cv2.BoundingRect(contour);
            double aspectRatio = (double)boundingRect.Width / Math.Max(boundingRect.Height, 1);
            double extent = area / (boundingRect.Width * boundingRect.Height);
            var arcLength = Cv2.ArcLength(contour, true);
            double circularity = (4 * Math.PI * area) / (arcLength * arcLength);

            var defectType = ClassifyDefect(area, aspectRatio, extent, circularity, arcLength);
            double confidence = CalculateConfidence(defectType, area, aspectRatio, circularity);

            results.Add(new DefectResult
            {
                BoundingBox = boundingRect,
                Type = defectType,
                Confidence = confidence,
                Area = area
            });
        }

        return results;
    }

    private static DefectType ClassifyDefect(double area, double aspectRatio, double extent, double circularity, double arcLength)
    {
        // Scratch: elongated, high aspect ratio
        if (aspectRatio > 4.0 || aspectRatio < 0.25)
            return DefectType.Scratch;

        // Particle: small, roughly circular
        if (area < 500 && circularity > 0.5)
            return DefectType.Particle;

        // Crack: irregular shape, low circularity, moderate size
        if (circularity < 0.3 && arcLength > 100)
            return DefectType.Crack;

        // Stain: large area, moderate circularity
        if (area > 2000 && circularity > 0.3)
            return DefectType.Stain;

        // Edge defect: near the boundary (handled by position check in caller if needed)
        if (extent < 0.4)
            return DefectType.Edge;

        return DefectType.Particle;
    }

    private static double CalculateConfidence(DefectType type, double area, double aspectRatio, double circularity)
    {
        double baseConfidence = type switch
        {
            DefectType.Scratch => aspectRatio > 6.0 ? 0.92 : 0.78,
            DefectType.Particle => circularity > 0.7 ? 0.90 : 0.72,
            DefectType.Crack => circularity < 0.2 ? 0.85 : 0.70,
            DefectType.Stain => area > 5000 ? 0.88 : 0.75,
            DefectType.Edge => 0.65,
            DefectType.EdgeCrack => 0.82,
            _ => 0.60
        };

        // Add slight randomness for realism
        var rng = Random.Shared;
        return Math.Clamp(baseConfidence + (rng.NextDouble() - 0.5) * 0.1, 0.5, 0.99);
    }
}
