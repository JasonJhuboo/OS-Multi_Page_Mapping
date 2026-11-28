using OsMapping.Models;

namespace OsMapping.Services;

public interface ICalibrationPageExporter
{
    byte[] Export(PrintScale scale, OsScale nominalScale, double marginMillimetres);
}
