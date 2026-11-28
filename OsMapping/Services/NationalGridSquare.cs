namespace OsMapping.Services;

public sealed record NationalGridSquare(string Letters, double WestMetres, double SouthMetres)
{
    private const double HundredKilometres = 100_000;
    private const string GridLetters = "ABCDEFGHJKLMNOPQRSTUVWXYZ";
    private const int LargestEastingSquare = 6;
    private const int LargestNorthingSquare = 12;

    public static bool TryParse(string text, out NationalGridSquare? square)
    {
        square = null;
        if (text.Length != 2)
        {
            return false;
        }

        int firstIndex = GridLetters.IndexOf(text[0]);
        int secondIndex = GridLetters.IndexOf(text[1]);
        if (firstIndex < 0 || secondIndex < 0)
        {
            return false;
        }

        int eastingSquares = (((firstIndex - 2) % 5) * 5) + (secondIndex % 5);
        int northingSquares = (19 - ((firstIndex / 5) * 5)) - (secondIndex / 5);
        bool insideNationalGrid =
            eastingSquares >= 0 && eastingSquares <= LargestEastingSquare &&
            northingSquares >= 0 && northingSquares <= LargestNorthingSquare;
        if (!insideNationalGrid)
        {
            return false;
        }

        square = new NationalGridSquare(text, eastingSquares * HundredKilometres, northingSquares * HundredKilometres);
        return true;
    }
}
