namespace WaferVision.Models;

/// <summary>
/// Full result of wafer edge analysis using the 25-segment CNN approach.
/// </summary>
public class EdgeAnalysisResult
{
    public List<EdgeSegmentResult> Segments { get; set; } = [];
    public int TotalSegments => Segments.Count;
    public int DefectiveSegments => Segments.Count(s => s.HasDefect);
    public bool IsDefective => DefectiveSegments > 0;
    public double OverallConfidence => Segments.Count > 0 ? Segments.Average(s => s.Confidence) : 0;

    /// <summary>Center X of detected wafer circle</summary>
    public int CenterX { get; set; }
    /// <summary>Center Y of detected wafer circle</summary>
    public int CenterY { get; set; }
    /// <summary>Radius of detected wafer circle</summary>
    public int Radius { get; set; }
    /// <summary>Inner radius of edge ring</summary>
    public int InnerRadius { get; set; }
}
