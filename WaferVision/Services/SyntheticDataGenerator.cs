using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

public class SyntheticDataGenerator
{
    private readonly Random _rng = new();
    private const int ImageSize = 512;

    /// <summary>
    /// Generate a synthetic wafer with edge cracks for the 25-segment analysis.
    /// </summary>
    public WaferImage GenerateWithEdgeCracks()
    {
        var mat = new Mat(ImageSize, ImageSize, MatType.CV_8UC3, new Scalar(30, 30, 30));
        var center = new Point(ImageSize / 2, ImageSize / 2);
        int radius = ImageSize / 2 - 20;

        // Draw wafer base
        Cv2.Circle(mat, center, radius, new Scalar(180, 180, 180), -1, LineTypes.AntiAlias);
        Cv2.Circle(mat, center, radius, new Scalar(140, 140, 140), 2, LineTypes.AntiAlias);

        // Add texture
        using var noise = new Mat(ImageSize, ImageSize, MatType.CV_8UC3);
        Cv2.Randn(noise, Scalar.All(0), Scalar.All(8));
        using var waferMask = Mat.Zeros(ImageSize, ImageSize, MatType.CV_8UC1).ToMat();
        Cv2.Circle(waferMask, center, radius - 5, Scalar.White, -1);
        using var maskedNoise = new Mat();
        Cv2.BitwiseAnd(noise, noise, maskedNoise, waferMask);
        Cv2.Add(mat, maskedNoise, mat);

        // Concentric rings
        for (int r = 40; r < radius; r += 60)
            Cv2.Circle(mat, center, r, new Scalar(175, 175, 175), 1, LineTypes.AntiAlias);

        // Generate edge cracks in random segments (2-6 cracks out of 25 segments)
        int crackCount = _rng.Next(2, 7);
        double degreesPerSegment = 360.0 / 25;
        int innerRadius = (int)(radius * 0.92);
        var usedSegments = new HashSet<int>();

        for (int i = 0; i < crackCount; i++)
        {
            int seg;
            do { seg = _rng.Next(0, 25); } while (usedSegments.Contains(seg));
            usedSegments.Add(seg);

            double startAngle = seg * degreesPerSegment;
            double midAngle = (startAngle + degreesPerSegment / 2) * Math.PI / 180.0;

            // Draw crack-like feature in the edge zone of this segment
            int edgeMid = (radius + innerRadius) / 2;
            int cx = (int)(center.X + edgeMid * Math.Cos(midAngle));
            int cy = (int)(center.Y + edgeMid * Math.Sin(midAngle));

            // Jagged crack line
            var points = new List<Point> { new(cx, cy) };
            int segments = _rng.Next(3, 8);
            for (int s = 0; s < segments; s++)
            {
                int dx = _rng.Next(-8, 9);
                int dy = _rng.Next(-8, 9);
                var last = points[^1];
                points.Add(new Point(last.X + dx, last.Y + dy));
            }

            var crackColor = new Scalar(40, 40, 40);
            for (int j = 0; j < points.Count - 1; j++)
                Cv2.Line(mat, points[j], points[j + 1], crackColor, _rng.Next(1, 3), LineTypes.AntiAlias);

            // Dark spot near crack
            Cv2.Circle(mat, new Point(cx + _rng.Next(-5, 6), cy + _rng.Next(-5, 6)),
                _rng.Next(3, 7), new Scalar(50, 50, 50), -1, LineTypes.AntiAlias);
        }

        return new WaferImage
        {
            FilePath = "synthetic_edge_wafer.png",
            Mat = mat
        };
    }

    public WaferImage Generate()
    {
        var mat = new Mat(ImageSize, ImageSize, MatType.CV_8UC3, new Scalar(30, 30, 30));
        var center = new Point(ImageSize / 2, ImageSize / 2);
        int radius = ImageSize / 2 - 20;

        // Draw wafer base (light gray circle with slight gradient feel)
        Cv2.Circle(mat, center, radius, new Scalar(180, 180, 180), -1, LineTypes.AntiAlias);
        Cv2.Circle(mat, center, radius, new Scalar(140, 140, 140), 2, LineTypes.AntiAlias);

        // Add subtle texture to wafer surface
        using var noise = new Mat(ImageSize, ImageSize, MatType.CV_8UC3);
        Cv2.Randn(noise, Scalar.All(0), Scalar.All(8));
        using var waferMask = Mat.Zeros(ImageSize, ImageSize, MatType.CV_8UC1).ToMat();
        Cv2.Circle(waferMask, center, radius - 5, Scalar.White, -1);
        using var maskedNoise = new Mat();
        Cv2.BitwiseAnd(noise, noise, maskedNoise, waferMask);
        Cv2.Add(mat, maskedNoise, mat);

        // Add concentric ring pattern (typical wafer appearance)
        for (int r = 40; r < radius; r += 60)
        {
            Cv2.Circle(mat, center, r, new Scalar(175, 175, 175), 1, LineTypes.AntiAlias);
        }

        // Generate random defects (3-8)
        int defectCount = _rng.Next(3, 9);
        for (int i = 0; i < defectCount; i++)
        {
            var type = (DefectType)_rng.Next(0, 5);
            DrawDefect(mat, type, center, radius);
        }

        return new WaferImage
        {
            FilePath = "synthetic_wafer.png",
            Mat = mat
        };
    }

    private void DrawDefect(Mat mat, DefectType type, Point center, int radius)
    {
        // Random position within wafer circle
        double angle = _rng.NextDouble() * 2 * Math.PI;
        double dist = _rng.NextDouble() * (radius - 40);
        int x = (int)(center.X + dist * Math.Cos(angle));
        int y = (int)(center.Y + dist * Math.Sin(angle));

        switch (type)
        {
            case DefectType.Scratch:
                DrawScratch(mat, x, y);
                break;
            case DefectType.Particle:
                DrawParticle(mat, x, y);
                break;
            case DefectType.Crack:
                DrawCrack(mat, x, y);
                break;
            case DefectType.Stain:
                DrawStain(mat, x, y);
                break;
            case DefectType.Edge:
                DrawEdgeDefect(mat, center, radius);
                break;
        }
    }

    private void DrawScratch(Mat mat, int x, int y)
    {
        double angle = _rng.NextDouble() * Math.PI;
        int length = _rng.Next(40, 120);
        int x2 = x + (int)(length * Math.Cos(angle));
        int y2 = y + (int)(length * Math.Sin(angle));
        int thickness = _rng.Next(1, 3);
        var color = new Scalar(60, 60, 60);
        Cv2.Line(mat, new Point(x, y), new Point(x2, y2), color, thickness, LineTypes.AntiAlias);
    }

    private void DrawParticle(Mat mat, int x, int y)
    {
        int particleRadius = _rng.Next(3, 10);
        var color = new Scalar(
            _rng.Next(200, 255),
            _rng.Next(200, 255),
            _rng.Next(200, 255)
        );
        Cv2.Circle(mat, new Point(x, y), particleRadius, color, -1, LineTypes.AntiAlias);
    }

    private void DrawCrack(Mat mat, int x, int y)
    {
        var points = new List<Point> { new(x, y) };
        int segments = _rng.Next(5, 12);
        for (int i = 0; i < segments; i++)
        {
            int dx = _rng.Next(-15, 16);
            int dy = _rng.Next(-15, 16);
            var last = points[^1];
            points.Add(new Point(last.X + dx, last.Y + dy));
        }
        var color = new Scalar(50, 50, 50);
        for (int i = 0; i < points.Count - 1; i++)
        {
            Cv2.Line(mat, points[i], points[i + 1], color, 1, LineTypes.AntiAlias);
        }
    }

    private void DrawStain(Mat mat, int x, int y)
    {
        int rx = _rng.Next(15, 40);
        int ry = _rng.Next(15, 40);
        double rotAngle = _rng.NextDouble() * 360;
        var color = new Scalar(140, 130, 120);
        Cv2.Ellipse(mat, new Point(x, y), new Size(rx, ry), rotAngle, 0, 360, color, -1, LineTypes.AntiAlias);
    }

    private void DrawEdgeDefect(Mat mat, Point center, int radius)
    {
        double angle = _rng.NextDouble() * 2 * Math.PI;
        int x = (int)(center.X + (radius - 15) * Math.Cos(angle));
        int y = (int)(center.Y + (radius - 15) * Math.Sin(angle));
        int size = _rng.Next(8, 20);
        var color = new Scalar(80, 70, 70);
        Cv2.Circle(mat, new Point(x, y), size, color, -1, LineTypes.AntiAlias);
    }
}
