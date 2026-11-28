using OsMapping.Models;

namespace OsMapping.Services;

public interface IScaleClassifier
{
    OsScale Classify(PageToGridTransform transform);
}
