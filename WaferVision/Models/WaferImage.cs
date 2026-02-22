using OpenCvSharp;

namespace WaferVision.Models;

public class WaferImage : IDisposable
{
    public string FilePath { get; set; } = string.Empty;
    public Mat Mat { get; set; } = new();
    public int Width => Mat.Width;
    public int Height => Mat.Height;
    public List<DefectResult> DefectResults { get; set; } = [];

    public void Dispose()
    {
        Mat?.Dispose();
        GC.SuppressFinalize(this);
    }
}
