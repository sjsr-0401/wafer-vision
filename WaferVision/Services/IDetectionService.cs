using WaferVision.Models;

namespace WaferVision.Services;

public interface IDetectionService
{
    List<DefectResult> Detect(WaferImage waferImage);
}
