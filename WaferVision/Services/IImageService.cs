using OpenCvSharp;
using WaferVision.Models;

namespace WaferVision.Services;

public interface IImageService
{
    WaferImage LoadImage(string filePath);
    Mat ToGrayscale(Mat src);
    Mat ApplyGaussianBlur(Mat src, int kernelSize = 5);
    Mat ApplyThreshold(Mat src, double thresh = 127, double maxVal = 255);
    Mat Preprocess(Mat src);
}
