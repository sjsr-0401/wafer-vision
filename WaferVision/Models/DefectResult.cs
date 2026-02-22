using OpenCvSharp;

namespace WaferVision.Models;

public class DefectResult
{
    public Rect BoundingBox { get; set; }
    public DefectType Type { get; set; }
    public double Confidence { get; set; }
    public double Area { get; set; }

    public override string ToString() =>
        $"{Type} ({Confidence:P0}) at [{BoundingBox.X},{BoundingBox.Y}] {BoundingBox.Width}x{BoundingBox.Height}, Area={Area:F0}";
}
