namespace WaferVision.Models;

/// <summary>
/// Result for one of the 25 edge segments in the wafer edge analysis.
/// Based on the KIPS paper approach: circular wafer divided into 25 angular segments.
/// </summary>
public class EdgeSegmentResult
{
    /// <summary>Segment index (0-24)</summary>
    public int SegmentIndex { get; set; }

    /// <summary>Start angle in degrees</summary>
    public double StartAngle { get; set; }

    /// <summary>End angle in degrees</summary>
    public double EndAngle { get; set; }

    /// <summary>Whether a crack defect was detected in this segment</summary>
    public bool HasDefect { get; set; }

    /// <summary>Confidence score from the CNN model or fallback (0.0 - 1.0)</summary>
    public double Confidence { get; set; }

    /// <summary>Expected input width for this segment's CNN model</summary>
    public int ModelInputWidth { get; set; }

    /// <summary>Expected input height for this segment's CNN model</summary>
    public int ModelInputHeight { get; set; }
}
