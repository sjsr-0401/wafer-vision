using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

public class SyntheticDataGenerator
{
    private readonly Random _rng = new();
    private const int ImageSize = 512;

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
