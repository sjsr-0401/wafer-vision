using System.IO;
using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

public class ImageService : IImageService
{
    public WaferImage LoadImage(string filePath)
    {
        var mat = Cv2.ImRead(filePath, ImreadModes.Color);
        if (mat.Empty())
            throw new FileNotFoundException($"Could not load image: {filePath}");

        return new WaferImage
        {
            FilePath = filePath,
            Mat = mat
        };
    }

    public Mat ToGrayscale(Mat src)
    {
        var gray = new Mat();
        if (src.Channels() == 1)
            src.CopyTo(gray);
        else
            Cv2.CvtColor(src, gray, ColorConversionCodes.BGR2GRAY);
        return gray;
    }

    public Mat ApplyGaussianBlur(Mat src, int kernelSize = 5)
    {
        var blurred = new Mat();
        Cv2.GaussianBlur(src, blurred, new Size(kernelSize, kernelSize), 0);
        return blurred;
    }

    public Mat ApplyThreshold(Mat src, double thresh = 127, double maxVal = 255)
    {
        var binary = new Mat();
        Cv2.Threshold(src, binary, thresh, maxVal, ThresholdTypes.Binary);
        return binary;
    }

    public Mat Preprocess(Mat src)
    {
        using var gray = ToGrayscale(src);
        using var blurred = ApplyGaussianBlur(gray, 5);
        return ApplyThreshold(blurred, 60, 255);
    }
}
