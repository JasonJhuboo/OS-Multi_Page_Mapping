namespace OsMapping.UnitTests.TestData;

public static class Sheet1Fixture
{
    public const double Label26CentreX = (75.24 + 85.80) / 2;
    public const double Label37CentreY = (800.60 + 807.07) / 2;

    private const double EastingLabelBottom = 816.39;
    private const double EastingLabelTop = 822.86;
    private const double NorthingLabelLeft = 14.94;
    private const double NorthingLabelRight = 25.50;

    public static PdfSheetContentBuilder CreateBuilder()
    {
        PdfSheetContentBuilder builder = new PdfSheetContentBuilder();
        AddGridLetters(builder);
        AddEastingLabels(builder);
        AddNorthingLabels(builder);
        AddDistractors(builder);
        return builder;
    }

    public static void AddEastingLabel(PdfSheetContentBuilder builder, string text, double left, double right)
    {
        builder.WithRun(text, left, EastingLabelBottom, right, EastingLabelTop);
    }

    public static void AddNorthingLabel(PdfSheetContentBuilder builder, string text, double bottom, double top)
    {
        builder.WithRun(text, NorthingLabelLeft, bottom, NorthingLabelRight, top);
    }

    public static void AddGridLetters(PdfSheetContentBuilder builder)
    {
        builder.WithRun("SO", 242.96, 817.39, 257.84, 825.36);
    }

    private static void AddEastingLabels(PdfSheetContentBuilder builder)
    {
        AddEastingLabel(builder, "26", 75.24, 85.80);
        AddEastingLabel(builder, "27", 188.49, 199.05);
        AddEastingLabel(builder, "28", 301.74, 312.30);
        AddEastingLabel(builder, "29", 414.99, 425.55);
        AddEastingLabel(builder, "30", 528.24, 538.80);
    }

    private static void AddNorthingLabels(PdfSheetContentBuilder builder)
    {
        AddNorthingLabel(builder, "37", 800.60, 807.07);
        AddNorthingLabel(builder, "36", 687.21, 693.68);
        AddNorthingLabel(builder, "35", 573.82, 580.29);
        AddNorthingLabel(builder, "34", 460.44, 466.91);
        AddNorthingLabel(builder, "33", 347.05, 353.52);
        AddNorthingLabel(builder, "32", 233.67, 240.14);
        AddNorthingLabel(builder, "31", 120.28, 126.75);
    }

    private static void AddDistractors(PdfSheetContentBuilder builder)
    {
        builder.WithRun("1", 5, 5, 8, 10.4);
        builder.WithRun("of", 10, 5, 17, 10.4);
        builder.WithRun("1", 19, 5, 24, 10.4);
        builder.WithRun("2026", 124.18, 20.26, 132.13, 22.86);
        builder.WithRun("L", 571, 500, 578, 507);
        builder.WithRun("L", 571, 490, 578, 497);
        builder.WithRun("A", 571, 480, 578, 487);
        builder.WithRun("N", 571, 470, 578, 477);
    }
}
