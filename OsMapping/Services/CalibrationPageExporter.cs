using System.Globalization;
using OsMapping.Models;
using OsMapping.Pdf;

namespace OsMapping.Services;

public sealed class CalibrationPageExporter : ICalibrationPageExporter
{
    private const double MetresPerKilometre = 1000;
    private const double RulerLengthMillimetres = 100;
    private const double RulerTickSpacingMillimetres = 10;
    private const double RulerTickLengthMillimetres = 4;
    private const double RulerOriginXMillimetres = 25;
    private const double HorizontalRulerYMillimetres = 235;
    private const double VerticalRulerBottomMillimetres = 110;
    private const double SquareLeftMillimetres = 70;
    private const double SquareBottomMillimetres = 140;
    private const double HeadingFontSize = 14;
    private const double BodyFontSize = 10;

    private readonly IPdfDocumentBuilderFactory builderFactory;

    public CalibrationPageExporter(IPdfDocumentBuilderFactory builderFactory)
    {
        this.builderFactory = builderFactory;
    }

    public byte[] Export(PrintScale scale, OsScale nominalScale, double marginMillimetres)
    {
        using IPdfDocumentBuilder builder = builderFactory.Create();
        builder.AddPage(
            Points(PrintOptions.A4ShortSideMillimetres),
            Points(PrintOptions.A4LongSideMillimetres));

        DrawInstructions(builder);
        DrawMarginOutline(builder, marginMillimetres);
        DrawHorizontalRuler(builder);
        DrawVerticalRuler(builder);
        DrawKilometreSquare(builder, scale, nominalScale);
        return builder.Save();
    }

    private static void DrawInstructions(IPdfDocumentBuilder builder)
    {
        builder.DrawText("Calibration page", Points(RulerOriginXMillimetres), Points(270), HeadingFontSize);
        builder.DrawText("Print at Scale: 100% / Actual size (not Fit to page).", Points(RulerOriginXMillimetres), Points(260), BodyFontSize);
        builder.DrawText("Then measure the rulers and the 1 km square below.", Points(RulerOriginXMillimetres), Points(254), BodyFontSize);
    }

    private static void DrawMarginOutline(IPdfDocumentBuilder builder, double marginMillimetres)
    {
        double margin = Points(marginMillimetres);
        PageRect outline = new PageRect(
            margin,
            margin,
            Points(PrintOptions.A4ShortSideMillimetres) - margin,
            Points(PrintOptions.A4LongSideMillimetres) - margin);
        builder.DrawRectangleOutline(outline);

        string marginText = marginMillimetres.ToString("0.#", CultureInfo.InvariantCulture);
        builder.DrawText(
            $"The outer box is the {marginText} mm margin. If any side of it is missing, increase the margin.",
            Points(RulerOriginXMillimetres),
            Points(30),
            BodyFontSize);
    }

    private static void DrawHorizontalRuler(IPdfDocumentBuilder builder)
    {
        double y = Points(HorizontalRulerYMillimetres);
        double start = Points(RulerOriginXMillimetres);
        double end = Points(RulerOriginXMillimetres + RulerLengthMillimetres);
        builder.DrawLine(start, y, end, y);
        for (double offset = 0; offset <= RulerLengthMillimetres; offset += RulerTickSpacingMillimetres)
        {
            double x = Points(RulerOriginXMillimetres + offset);
            builder.DrawLine(x, y, x, y - Points(RulerTickLengthMillimetres));
        }

        builder.DrawText("100 mm", end + Points(3), y - Points(3), BodyFontSize);
    }

    private static void DrawVerticalRuler(IPdfDocumentBuilder builder)
    {
        double x = Points(RulerOriginXMillimetres);
        double bottom = Points(VerticalRulerBottomMillimetres);
        double top = Points(VerticalRulerBottomMillimetres + RulerLengthMillimetres);
        builder.DrawLine(x, bottom, x, top);
        for (double offset = 0; offset <= RulerLengthMillimetres; offset += RulerTickSpacingMillimetres)
        {
            double y = Points(VerticalRulerBottomMillimetres + offset);
            builder.DrawLine(x, y, x + Points(RulerTickLengthMillimetres), y);
        }

        builder.DrawText("100 mm", x - Points(4), bottom - Points(6), BodyFontSize);
    }

    private static void DrawKilometreSquare(IPdfDocumentBuilder builder, PrintScale scale, OsScale nominalScale)
    {
        double left = Points(SquareLeftMillimetres);
        double bottom = Points(SquareBottomMillimetres);
        double width = MetresPerKilometre * scale.PointsPerMetreEasting;
        double height = MetresPerKilometre * scale.PointsPerMetreNorthing;
        builder.DrawRectangleOutline(new PageRect(left, bottom, left + width, bottom + height));

        string widthText = (MetresPerKilometre * scale.MillimetresPerMetreEasting).ToString("0.0", CultureInfo.InvariantCulture);
        string heightText = (MetresPerKilometre * scale.MillimetresPerMetreNorthing).ToString("0.0", CultureInfo.InvariantCulture);
        builder.DrawText(
            $"1 km square at {ScaleText.Format(nominalScale)}: should measure {widthText} mm wide x {heightText} mm tall",
            left,
            bottom - Points(6),
            BodyFontSize);
    }

    private static double Points(double millimetres)
    {
        return millimetres * PrintScale.PointsPerMillimetre;
    }
}
