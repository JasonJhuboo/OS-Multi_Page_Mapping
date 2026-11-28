using System.Text.RegularExpressions;
using OsMapping.Models;

namespace OsMapping.Services;

public sealed partial class Georeferencer : IGeoreferencer
{
    private const double MetresPerKilometre = 1000;
    private const int KilometresPerGridSquare = 100;
    private const double FrameEdgeTolerancePoints = 1.5;
    private const double LargestAllowedResidualPoints = 1.5;
    private const double LargestAllowedAxisScaleDifference = 0.01;

    public PageToGridTransform Georeference(PdfSheetContent content)
    {
        PageRect frame = content.MapFrame;
        NationalGridSquare square = FindGridSquare(content.TextRuns, frame);
        List<GridLabel> eastingLabels = new List<GridLabel>();
        List<GridLabel> northingLabels = new List<GridLabel>();

        foreach (TextRun run in content.TextRuns)
        {
            if (!TwoDigitLabel().IsMatch(run.Text))
            {
                continue;
            }

            int kilometres = int.Parse(run.Text);
            if (IsEastingLabel(run.Bounds, frame))
            {
                eastingLabels.Add(new GridLabel(run.Bounds.CentreX, kilometres));
            }
            else if (IsNorthingLabel(run.Bounds, frame))
            {
                northingLabels.Add(new GridLabel(run.Bounds.CentreY, kilometres));
            }
        }

        AxisMapping easting = FitAxis("easting", eastingLabels, square.WestMetres);
        AxisMapping northing = FitAxis("northing", northingLabels, square.SouthMetres);
        RequireMatchingAxisScales(easting, northing);
        return new PageToGridTransform(easting, northing);
    }

    private static NationalGridSquare FindGridSquare(IReadOnlyList<TextRun> runs, PageRect frame)
    {
        NationalGridSquare? found = null;
        foreach (TextRun run in runs)
        {
            if (!IsOutsideFrame(run.Bounds, frame))
            {
                continue;
            }

            if (!NationalGridSquare.TryParse(run.Text, out NationalGridSquare? square) || square is null)
            {
                continue;
            }

            if (found is not null && found.Letters != square.Letters)
            {
                throw new GeoreferenceException(
                    $"The sheet shows more than one 100 km grid square ({found.Letters} and {square.Letters}); sheets that cross a 100 km boundary are not supported yet.");
            }

            found = square;
        }

        return found ?? throw new GeoreferenceException("No 100 km grid square letters (such as SO) were found around the map frame.");
    }

    private static bool IsOutsideFrame(PageRect run, PageRect frame)
    {
        bool overlapsFrame = run.Right > frame.Left && run.Left < frame.Right && run.Top > frame.Bottom && run.Bottom < frame.Top;
        return !overlapsFrame;
    }

    private static bool IsEastingLabel(PageRect label, PageRect frame)
    {
        bool aboveFrame = label.Bottom >= frame.Top - FrameEdgeTolerancePoints;
        bool belowFrame = label.Top <= frame.Bottom + FrameEdgeTolerancePoints;
        bool alongFrame = label.CentreX >= frame.Left && label.CentreX <= frame.Right;
        return (aboveFrame || belowFrame) && alongFrame;
    }

    private static bool IsNorthingLabel(PageRect label, PageRect frame)
    {
        bool leftOfFrame = label.Right <= frame.Left + FrameEdgeTolerancePoints;
        bool rightOfFrame = label.Left >= frame.Right - FrameEdgeTolerancePoints;
        bool alongFrame = label.CentreY >= frame.Bottom && label.CentreY <= frame.Top;
        return (leftOfFrame || rightOfFrame) && alongFrame;
    }

    private static AxisMapping FitAxis(string axisName, List<GridLabel> labels, double squareOriginMetres)
    {
        List<LabelSample> samples = ToSamplesInMetres(labels, squareOriginMetres);
        if (CountDistinctPositions(samples) < 2)
        {
            throw new GeoreferenceException($"Found fewer than two {axisName} grid labels on the sheet.");
        }

        LeastSquaresLine line = LeastSquaresLine.Fit(samples);
        if (line.Slope <= 0)
        {
            throw new GeoreferenceException($"The {axisName} grid labels do not increase across the sheet.");
        }

        double largestResidualPoints = line.LargestResidual / line.Slope;
        if (largestResidualPoints > LargestAllowedResidualPoints)
        {
            throw new GeoreferenceException($"The {axisName} grid labels are unevenly spaced (off by {largestResidualPoints:F1} pt).");
        }

        return new AxisMapping(line.Intercept, line.Slope);
    }

    private static List<LabelSample> ToSamplesInMetres(List<GridLabel> labels, double squareOriginMetres)
    {
        List<GridLabel> ordered = new List<GridLabel>(labels);
        ordered.Sort((first, second) => first.PagePosition.CompareTo(second.PagePosition));

        List<LabelSample> samples = new List<LabelSample>();
        int kilometresFromEarlierSquares = 0;
        int previousKilometres = int.MinValue;
        foreach (GridLabel label in ordered)
        {
            bool crossedIntoNextGridSquare = label.Kilometres < previousKilometres;
            if (crossedIntoNextGridSquare)
            {
                kilometresFromEarlierSquares += KilometresPerGridSquare;
            }

            double kilometres = label.Kilometres + kilometresFromEarlierSquares;
            samples.Add(new LabelSample(label.PagePosition, squareOriginMetres + (kilometres * MetresPerKilometre)));
            previousKilometres = label.Kilometres;
        }

        return samples;
    }

    private static int CountDistinctPositions(List<LabelSample> samples)
    {
        HashSet<double> positions = new HashSet<double>();
        foreach (LabelSample sample in samples)
        {
            positions.Add(Math.Round(sample.PagePosition, 1));
        }

        return positions.Count;
    }

    private static void RequireMatchingAxisScales(AxisMapping easting, AxisMapping northing)
    {
        double difference = Math.Abs(easting.MetresPerPoint - northing.MetresPerPoint) / easting.MetresPerPoint;
        if (difference > LargestAllowedAxisScaleDifference)
        {
            throw new GeoreferenceException($"The easting and northing scales differ by {difference:P1}; the sheet may be distorted.");
        }
    }

    [GeneratedRegex(@"^\d{2}$")]
    private static partial Regex TwoDigitLabel();

    private sealed record GridLabel(double PagePosition, int Kilometres);
}
